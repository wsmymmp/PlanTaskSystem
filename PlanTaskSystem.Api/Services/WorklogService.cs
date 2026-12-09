using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 工时填报与审批：填报 → 项目经理审批 → 计入人工成本与预算
/// </summary>
public class WorklogService : IWorklogService
{
    private static readonly Dictionary<int, string> StatusNames = new()
    {
        { 0, "待审批" },
        { 1, "已通过" },
        { 2, "已驳回" }
    };

    private readonly AppDbContext _db;
    private readonly INotificationService _notify;

    public WorklogService(AppDbContext db, INotificationService notify)
    {
        _db = db;
        _notify = notify;
    }

    public async Task<ApiResult> SaveAsync(WorklogSaveDto dto, long operUserId)
    {
        if (dto.Hours <= 0) return ApiResult.Fail("工时必须大于 0");
        if (dto.Hours > 24) return ApiResult.Fail("单日工时不能超过 24 小时");
        if (string.IsNullOrWhiteSpace(dto.Content)) return ApiResult.Fail("请填写工作内容");
        if (dto.Content.Length > 500) return ApiResult.Fail("工作内容不能超过 500 字");
        if (dto.WorkDate == default) return ApiResult.Fail("请选择工作日期");
        if (dto.WorkDate.Date > DateTime.Now.Date.AddDays(1))
            return ApiResult.Fail("不能填报未来日期的工时");

        long? projectId = dto.ProjectId;

        if (dto.TaskId.HasValue && dto.TaskId.Value > 0)
        {
            var task = await _db.Tasks.FindAsync(dto.TaskId.Value);
            if (task == null) return ApiResult.Fail("关联任务不存在");
            projectId ??= task.ProjectId;
        }

        if (projectId.HasValue && !await _db.Projects.AnyAsync(p => p.Id == projectId.Value))
            return ApiResult.Fail("关联项目不存在");

        Worklog log;

        if (dto.Id == 0)
        {
            log = new Worklog
            {
                TaskId = dto.TaskId,
                ProjectId = projectId,
                UserId = operUserId,
                WorkDate = dto.WorkDate.Date,
                Hours = Math.Round(dto.Hours, 2),
                Content = dto.Content.Trim(),
                Status = 0,
                CreateTime = DateTime.Now
            };
            _db.Worklogs.Add(log);
            await _db.SaveChangesAsync();
        }
        else
        {
            var existing = await _db.Worklogs.FindAsync(dto.Id);
            if (existing == null) return ApiResult.Fail("工时记录不存在");
            log = existing;
            if (log.UserId != operUserId) return ApiResult.Fail("只能修改自己填报的工时");
            if (log.Status != 0) return ApiResult.Fail("已审批的工时不能修改");

            log.TaskId = dto.TaskId;
            log.ProjectId = projectId;
            log.WorkDate = dto.WorkDate.Date;
            log.Hours = Math.Round(dto.Hours, 2);
            log.Content = dto.Content.Trim();
            await _db.SaveChangesAsync();
        }

        await _notify.AddToRolesAsync(new[] { "admin", "manager" },
            "工时待审批",
            $"{await GetUserNameAsync(operUserId)} 提交了 {log.WorkDate:yyyy-MM-dd} 的工时 {log.Hours} 小时",
            "worklog", "/worklogAudit", operUserId);

        return ApiResult.Ok("填报成功，等待审批");
    }

    public async Task<ApiResult> DeleteAsync(long id, long operUserId)
    {
        var log = await _db.Worklogs.FindAsync(id);
        if (log == null) return ApiResult.Fail("工时记录不存在");
        if (log.UserId != operUserId) return ApiResult.Fail("只能删除自己填报的工时");
        if (log.Status == 1) return ApiResult.Fail("已通过的工时不能删除");

        _db.Worklogs.Remove(log);
        await _db.SaveChangesAsync();

        if (log.ProjectId.HasValue) await SyncLaborCostAsync(log.ProjectId.Value);
        return ApiResult.Ok("已删除");
    }

    public async Task<ApiResult> AuditAsync(WorklogAuditDto dto, long auditUserId)
    {
        var log = await _db.Worklogs.FindAsync(dto.Id);
        if (log == null) return ApiResult.Fail("工时记录不存在");
        if (log.Status != 0) return ApiResult.Fail("该工时已审批，不能重复处理");
        if (!dto.Pass && string.IsNullOrWhiteSpace(dto.Remark))
            return ApiResult.Fail("驳回时必须填写审批意见");

        log.Status = dto.Pass ? 1 : 2;
        log.AuditUserId = auditUserId;
        log.AuditRemark = dto.Remark;
        log.AuditTime = DateTime.Now;
        await _db.SaveChangesAsync();

        if (log.ProjectId.HasValue) await SyncLaborCostAsync(log.ProjectId.Value);

        await _notify.AddAsync(log.UserId,
            dto.Pass ? "工时已通过" : "工时被驳回",
            $"{log.WorkDate:yyyy-MM-dd} 的 {log.Hours} 小时工时{(dto.Pass ? "已通过" : "被驳回")}：{dto.Remark}",
            "worklog", "/worklog");

        return ApiResult.Ok(dto.Pass ? "审批通过" : "已驳回");
    }

    public async Task<ApiResult<PageResult<WorklogDto>>> GetPageAsync(PageQuery query, long? projectId, long? userId, int? status, DateTime? start, DateTime? end)
    {
        var q = _db.Worklogs.AsQueryable();

        if (projectId.HasValue) q = q.Where(w => w.ProjectId == projectId.Value);
        if (userId.HasValue) q = q.Where(w => w.UserId == userId.Value);
        if (status.HasValue) q = q.Where(w => w.Status == status.Value);
        if (start.HasValue) q = q.Where(w => w.WorkDate >= start.Value.Date);
        if (end.HasValue) q = q.Where(w => w.WorkDate <= end.Value.Date);

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var kw = query.Keyword.Trim();
            q = q.Where(w => w.Content.Contains(kw));
        }

        var total = await q.CountAsync();

        var raw = await q
            .OrderByDescending(w => w.WorkDate)
            .ThenByDescending(w => w.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(w => new
            {
                w.Id,
                w.TaskId,
                TaskTitle = _db.Tasks.Where(t => t.Id == w.TaskId).Select(t => t.TaskTitle).FirstOrDefault() ?? "",
                w.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == w.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                w.UserId,
                UserName = _db.SysUsers.Where(u => u.Id == w.UserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                w.WorkDate,
                w.Hours,
                w.Content,
                w.Status,
                w.AuditRemark,
                AuditUserName = _db.SysUsers.Where(u => u.Id == w.AuditUserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                w.AuditTime,
                Rate = _db.SysUsers.Where(u => u.Id == w.UserId).Select(u => u.HourlyRate).FirstOrDefault(),
                w.CreateTime
            })
            .ToListAsync();

        var list = raw.Select(x => new WorklogDto
        {
            Id = x.Id,
            TaskId = x.TaskId,
            TaskTitle = x.TaskTitle,
            ProjectId = x.ProjectId,
            ProjectName = x.ProjectName,
            UserId = x.UserId,
            UserName = x.UserName,
            WorkDate = x.WorkDate,
            Hours = x.Hours,
            Content = x.Content,
            Status = x.Status,
            StatusName = StatusNames.GetValueOrDefault(x.Status, x.Status.ToString()),
            AuditRemark = x.AuditRemark,
            AuditUserName = string.IsNullOrEmpty(x.AuditUserName) ? null : x.AuditUserName,
            AuditTime = x.AuditTime,
            Cost = Math.Round(x.Hours * x.Rate, 2),
            CreateTime = x.CreateTime
        }).ToList();

        return ApiResult<PageResult<WorklogDto>>.Ok(new PageResult<WorklogDto> { Total = total, List = list });
    }

    public async Task<ApiResult<WorklogStatDto>> GetStatAsync(long? projectId, DateTime? start, DateTime? end)
    {
        var q = _db.Worklogs.AsQueryable();
        if (projectId.HasValue) q = q.Where(w => w.ProjectId == projectId.Value);
        if (start.HasValue) q = q.Where(w => w.WorkDate >= start.Value.Date);
        if (end.HasValue) q = q.Where(w => w.WorkDate <= end.Value.Date);

        var logs = await q.ToListAsync();
        var rates = await _db.SysUsers.ToDictionaryAsync(u => u.Id, u => u.HourlyRate);
        var userNames = await _db.SysUsers.ToDictionaryAsync(u => u.Id, u => u.RealName);
        var projectNames = await _db.Projects.ToDictionaryAsync(p => p.Id, p => p.ProjectName);

        double Cost(Worklog w) => w.Hours * rates.GetValueOrDefault(w.UserId, 0);

        var stat = new WorklogStatDto
        {
            TotalHours = Math.Round(logs.Sum(w => w.Hours), 2),
            ApprovedHours = Math.Round(logs.Where(w => w.Status == 1).Sum(w => w.Hours), 2),
            PendingHours = Math.Round(logs.Where(w => w.Status == 0).Sum(w => w.Hours), 2),
            LaborCost = Math.Round(logs.Where(w => w.Status == 1).Sum(Cost), 2),
            ByUser = logs.GroupBy(w => w.UserId)
                .Select(g => new WorklogStatItemDto
                {
                    Name = userNames.GetValueOrDefault(g.Key, $"#{g.Key}"),
                    Hours = Math.Round(g.Sum(w => w.Hours), 2),
                    Cost = Math.Round(g.Where(w => w.Status == 1).Sum(Cost), 2)
                })
                .OrderByDescending(x => x.Hours)
                .ToList(),
            ByProject = logs.Where(w => w.ProjectId.HasValue)
                .GroupBy(w => w.ProjectId!.Value)
                .Select(g => new WorklogStatItemDto
                {
                    Name = projectNames.GetValueOrDefault(g.Key, $"#{g.Key}"),
                    Hours = Math.Round(g.Sum(w => w.Hours), 2),
                    Cost = Math.Round(g.Where(w => w.Status == 1).Sum(Cost), 2)
                })
                .OrderByDescending(x => x.Hours)
                .ToList()
        };

        return ApiResult<WorklogStatDto>.Ok(stat);
    }

    /// <summary>
    /// 按已通过工时重算项目人工成本，回写「人力」预算科目的实际发生额
    /// </summary>
    private async Task SyncLaborCostAsync(long projectId)
    {
        var logs = await _db.Worklogs
            .Where(w => w.ProjectId == projectId && w.Status == 1)
            .ToListAsync();

        var rates = await _db.SysUsers.ToDictionaryAsync(u => u.Id, u => u.HourlyRate);
        var cost = Math.Round(logs.Sum(w => w.Hours * rates.GetValueOrDefault(w.UserId, 0)), 2);

        var item = await _db.BudgetItems
            .FirstOrDefaultAsync(b => b.ProjectId == projectId && b.Category == "人力");

        if (item == null)
        {
            item = new BudgetItem { ProjectId = projectId, Category = "人力", BudgetAmount = 0, ActualAmount = cost };
            _db.BudgetItems.Add(item);
        }
        else
        {
            item.ActualAmount = cost;
            item.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();
    }

    private async Task<string> GetUserNameAsync(long userId)
    {
        return await _db.SysUsers.Where(u => u.Id == userId).Select(u => u.RealName).FirstOrDefaultAsync() ?? "成员";
    }
}
