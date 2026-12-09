using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>项目里程碑实现</summary>
public class MilestoneService : IMilestoneService
{
    private readonly AppDbContext _db;

    public MilestoneService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult> SaveAsync(MilestoneSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return ApiResult.Fail("里程碑名称不能为空");
        if (dto.Name.Length > 100) return ApiResult.Fail("里程碑名称不能超过 100 字");
        if (dto.PlanDate == default) return ApiResult.Fail("请选择计划日期");
        if (dto.Status is < 0 or > 3) return ApiResult.Fail("里程碑状态不合法");

        if (!await _db.Projects.AnyAsync(p => p.Id == dto.ProjectId))
            return ApiResult.Fail("所属项目不存在");
        if (!await _db.SysUsers.AnyAsync(u => u.Id == dto.OwnerUserId))
            return ApiResult.Fail("负责人不存在");

        if (dto.Id == 0)
        {
            _db.Milestones.Add(new Core.Entities.Milestone
            {
                ProjectId = dto.ProjectId,
                Name = dto.Name.Trim(),
                PlanDate = dto.PlanDate.Date,
                ActualDate = dto.ActualDate,
                Status = dto.Status,
                OwnerUserId = dto.OwnerUserId,
                Remark = dto.Remark
            });
        }
        else
        {
            var item = await _db.Milestones.FindAsync(dto.Id);
            if (item == null) return ApiResult.Fail("里程碑不存在");

            item.ProjectId = dto.ProjectId;
            item.Name = dto.Name.Trim();
            item.PlanDate = dto.PlanDate.Date;
            item.ActualDate = dto.ActualDate;
            item.Status = dto.Status;
            item.OwnerUserId = dto.OwnerUserId;
            item.Remark = dto.Remark;
            item.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("里程碑保存成功");
    }

    public async Task<ApiResult> DeleteAsync(long id)
    {
        var item = await _db.Milestones.FindAsync(id);
        if (item == null) return ApiResult.Fail("里程碑不存在");

        // 解除任务与里程碑的关联，避免任务挂在不存在的节点上
        await _db.Tasks.Where(t => t.MilestoneId == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.MilestoneId, (long?)null));

        _db.Milestones.Remove(item);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<MilestoneDto>>> GetPageAsync(PageQuery query, long? projectId, int? status)
    {
        var q = _db.Milestones.AsQueryable();
        if (projectId.HasValue) q = q.Where(m => m.ProjectId == projectId.Value);
        if (status.HasValue) q = q.Where(m => m.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var kw = query.Keyword.Trim();
            q = q.Where(m => m.Name.Contains(kw));
        }

        var total = await q.CountAsync();

        var raw = await q
            .OrderBy(m => m.PlanDate)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(m => new
            {
                m.Id,
                m.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == m.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                m.Name,
                m.PlanDate,
                m.ActualDate,
                m.Status,
                m.OwnerUserId,
                OwnerName = _db.SysUsers.Where(u => u.Id == m.OwnerUserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                m.Remark,
                TaskCount = _db.Tasks.Count(t => t.MilestoneId == m.Id),
                DoneTaskCount = _db.Tasks.Count(t => t.MilestoneId == m.Id && t.Status == Core.Enums.TaskStatusEnum.Finished)
            })
            .ToListAsync();

        var today = DateTime.Now.Date;
        var list = raw.Select(x => new MilestoneDto
        {
            Id = x.Id,
            ProjectId = x.ProjectId,
            ProjectName = x.ProjectName,
            Name = x.Name,
            PlanDate = x.PlanDate,
            ActualDate = x.ActualDate,
            Status = x.Status,
            OwnerUserId = x.OwnerUserId,
            OwnerName = x.OwnerName,
            Remark = x.Remark,
            TaskCount = x.TaskCount,
            DoneTaskCount = x.DoneTaskCount,
            IsOverdue = x.Status != 2 && x.PlanDate.Date < today
        }).ToList();

        return ApiResult<PageResult<MilestoneDto>>.Ok(new PageResult<MilestoneDto> { Total = total, List = list });
    }
}
