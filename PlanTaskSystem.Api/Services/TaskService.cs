using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Core.Enums;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 任务 / 工作日程分解实现：保存任务并自动检测同一负责人的时间冲突
/// </summary>
public class TaskService : ITaskService
{
    private readonly AppDbContext _db;
    private readonly IRedisService _redis;

    private static readonly Dictionary<int, string> StatusNames = new()
    {
        { (int)TaskStatusEnum.WaitStart, "待开始" },
        { (int)TaskStatusEnum.Running, "进行中" },
        { (int)TaskStatusEnum.Finished, "已完成" },
        { (int)TaskStatusEnum.Overdue, "逾期" }
    };

    public TaskService(AppDbContext db, IRedisService redis)
    {
        _db = db;
        _redis = redis;
    }

    public async Task<ApiResult> SaveTaskAsync(TaskSaveDto dto, long operUserId)
    {
        // ---------- 参数校验 ----------
        if (string.IsNullOrWhiteSpace(dto.TaskTitle))
            return ApiResult.Fail("任务标题不能为空");
        if (dto.TaskTitle.Length > 100)
            return ApiResult.Fail("任务标题不能超过 100 字");
        if (dto.UserId <= 0)
            return ApiResult.Fail("请选择负责人");
        if (dto.StartTime == default || dto.EndTime == default)
            return ApiResult.Fail("请填写开始与结束时间");
        if (dto.EndTime <= dto.StartTime)
            return ApiResult.Fail("结束时间必须晚于开始时间");

        var assigneeExists = await _db.SysUsers.AnyAsync(u => u.Id == dto.UserId);
        if (!assigneeExists) return ApiResult.Fail("负责人不存在");

        // 前置任务：不能是自己，且必须存在
        var predecessorIds = (dto.PredecessorIds ?? new List<long>())
            .Where(id => id > 0 && id != dto.Id)
            .Distinct()
            .ToList();

        if (predecessorIds.Count > 0)
        {
            var missing = await _db.Tasks
                .Where(t => predecessorIds.Contains(t.Id))
                .CountAsync();
            if (missing != predecessorIds.Count) return ApiResult.Fail("存在无效的前置任务");
        }

        if (dto.MilestoneId.HasValue && !await _db.Milestones.AnyAsync(m => m.Id == dto.MilestoneId.Value))
            return ApiResult.Fail("关联的里程碑不存在");

        // 按负责人加锁：避免并发保存导致冲突判定漏检
        var lockKey = $"lock:task:user:{dto.UserId}";
        var lockValue = Guid.NewGuid().ToString();
        if (!await _redis.LockAsync(lockKey, lockValue, 3000))
            return ApiResult.Fail("操作繁忙，请稍后重试");

        try
        {
            // 时间段重叠判定（左闭右开）：已有开始 < 新结束 且 已有结束 > 新开始
            // 已完成的任务不再占用时间，不参与冲突判定
            var conflictTitle = await _db.Tasks
                .Where(t => t.UserId == dto.UserId
                            && t.Id != dto.Id
                            && t.Status != TaskStatusEnum.Finished
                            && t.StartTime != null && t.EndTime != null
                            && t.StartTime < dto.EndTime
                            && t.EndTime > dto.StartTime)
                .Select(t => t.TaskTitle)
                .FirstOrDefaultAsync();

            TaskEntity? task = null;

            if (dto.Id == 0)
            {
                task = new TaskEntity
                {
                    TaskTitle = dto.TaskTitle.Trim(),
                    ProjectId = dto.ProjectId,
                    UserId = dto.UserId,
                    StartTime = dto.StartTime,
                    EndTime = dto.EndTime,
                    Status = TaskStatusEnum.WaitStart,
                    Priority = dto.Priority,
                    Progress = dto.Progress is < 0 or > 100 ? 0 : dto.Progress,
                    MilestoneId = dto.MilestoneId,
                    PredecessorIds = string.Join(",", predecessorIds),
                    EstimateHours = dto.EstimateHours < 0 ? 0 : dto.EstimateHours,
                    TagIds = dto.TagIds == null ? "" : string.Join(",", dto.TagIds)
                };
                _db.Tasks.Add(task);
            }
            else
            {
                task = await _db.Tasks.FindAsync(dto.Id);
                if (task == null) return ApiResult.Fail("任务不存在");

                // 变更日志：记录原时间与新时间
                _db.TaskChangeLogs.Add(new TaskChangeLog
                {
                    TaskId = task.Id,
                    TaskName = task.TaskTitle,
                    ChangeContent = string.IsNullOrWhiteSpace(dto.ChangeContent) ? "修改任务" : dto.ChangeContent,
                    OldValue = $"{task.StartTime:yyyy-MM-dd HH:mm}~{task.EndTime:yyyy-MM-dd HH:mm}",
                    NewValue = $"{dto.StartTime:yyyy-MM-dd HH:mm}~{dto.EndTime:yyyy-MM-dd HH:mm}",
                    ChangeReason = dto.ChangeReason,
                    OperateUserId = operUserId
                });

                // 修复：编辑时同步项目、优先级、进度（原实现只更新标题/时间/标签，改项目会丢失）
                task.TaskTitle = dto.TaskTitle.Trim();
                task.ProjectId = dto.ProjectId;
                task.UserId = dto.UserId;
                task.StartTime = dto.StartTime;
                task.EndTime = dto.EndTime;
                task.Priority = dto.Priority;
                task.Progress = dto.Progress is < 0 or > 100 ? 0 : dto.Progress;
                task.TagIds = dto.TagIds == null ? "" : string.Join(",", dto.TagIds);
                task.MilestoneId = dto.MilestoneId;
                task.PredecessorIds = string.Join(",", predecessorIds);
                task.EstimateHours = dto.EstimateHours < 0 ? 0 : dto.EstimateHours;
                task.UpdateTime = DateTime.Now;
            }

            await _db.SaveChangesAsync();

            // 冲突标记双向刷新：不仅标记新任务，也修正被冲突影响的其他任务
            await RefreshConflictFlagsAsync(dto.UserId);
            await InvalidateDashboardAsync(operUserId, dto.UserId);

            return string.IsNullOrEmpty(conflictTitle)
                ? ApiResult.Ok("保存成功")
                : ApiResult.Ok($"保存成功，但与「{conflictTitle}」时间冲突");
        }
        finally
        {
            await _redis.UnLockAsync(lockKey, lockValue);
        }
    }

    public async Task<ApiResult> UpdateStatusAsync(TaskStatusUpdateDto dto, long operUserId)
    {
        // 逾期状态由系统按时间判定，不允许手动设置
        if (dto.Status is not ((int)TaskStatusEnum.WaitStart or (int)TaskStatusEnum.Running or (int)TaskStatusEnum.Finished))
            return ApiResult.Fail("不允许直接设置为逾期状态");

        var task = await _db.Tasks.FindAsync(dto.Id);
        if (task == null) return ApiResult.Fail("任务不存在");

        var oldStatus = (int)task.Status;
        if (oldStatus == dto.Status) return ApiResult.Ok("状态未变化");

        _db.TaskChangeLogs.Add(new TaskChangeLog
        {
            TaskId = task.Id,
            TaskName = task.TaskTitle,
            ChangeContent = "状态变更",
            OldValue = StatusNames.GetValueOrDefault(oldStatus, oldStatus.ToString()),
            NewValue = StatusNames.GetValueOrDefault(dto.Status, dto.Status.ToString()),
            ChangeReason = dto.ChangeReason,
            OperateUserId = operUserId
        });

        task.Status = (TaskStatusEnum)dto.Status;
        task.UpdateTime = DateTime.Now;

        // 进度联动：完成置 100%；进行中且未起步置 50%
        if (task.Status == TaskStatusEnum.Finished)
            task.Progress = 100;
        else if (task.Status == TaskStatusEnum.Running && task.Progress == 0)
            task.Progress = 50;

        await _db.SaveChangesAsync();
        await RefreshConflictFlagsAsync(task.UserId);
        await InvalidateDashboardAsync(operUserId, task.UserId);

        return ApiResult.Ok("状态已更新");
    }

    public async Task<ApiResult<List<TaskBoardDto>>> GetBoardAsync(long? projectId, long operUserId)
    {
        // 指定项目时展示项目内全部任务（便于项目经理统筹），未指定时只看自己的任务
        var query = _db.Tasks.AsQueryable();
        query = projectId.HasValue
            ? query.Where(t => t.ProjectId == projectId.Value)
            : query.Where(t => t.UserId == operUserId);

        var list = await query
            .OrderBy(t => t.Status)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.StartTime)
            .Select(t => new TaskBoardDto
            {
                Id = t.Id,
                TaskTitle = t.TaskTitle,
                ProjectId = t.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == t.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                UserId = t.UserId,
                UserName = _db.SysUsers.Where(u => u.Id == t.UserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                Status = (int)t.Status,
                Priority = t.Priority,
                Progress = t.Progress,
                IsTimeConflict = t.IsTimeConflict,
                StartTime = t.StartTime,
                EndTime = t.EndTime
            })
            .ToListAsync();

        return ApiResult<List<TaskBoardDto>>.Ok(list);
    }

    /// <summary>
    /// 重算某负责人所有未完成任务的时间冲突标记，保证新旧任务标记一致
    /// </summary>
    private async Task RefreshConflictFlagsAsync(long userId)
    {
        var tasks = await _db.Tasks
            .Where(t => t.UserId == userId && t.StartTime != null && t.EndTime != null)
            .ToListAsync();

        foreach (var task in tasks)
        {
            var hasConflict = task.Status != TaskStatusEnum.Finished && tasks.Any(other =>
                other.Id != task.Id
                && other.Status != TaskStatusEnum.Finished
                && other.StartTime < task.EndTime
                && other.EndTime > task.StartTime);

            task.IsTimeConflict = hasConflict ? 1 : 0;
        }

        await _db.SaveChangesAsync();
    }

    private async Task InvalidateDashboardAsync(long operUserId, long assigneeUserId)
    {
        await _redis.RemoveAsync($"dashboard:user:{operUserId}");
        if (assigneeUserId != operUserId)
            await _redis.RemoveAsync($"dashboard:user:{assigneeUserId}");
    }
}
