using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Core.Enums;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 项目变更管理实现
/// </summary>
public class ProjectChangeService : IProjectChangeService
{
    private readonly AppDbContext _db;

    public ProjectChangeService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult> SaveChangeAsync(ChangeSaveDto dto, long applyUserId, string applyUserName)
    {
        if (dto.ProjectId <= 0) return ApiResult.Fail("请选择所属项目");
        if (string.IsNullOrWhiteSpace(dto.ChangeTitle)) return ApiResult.Fail("变更标题不能为空");
        if (string.IsNullOrWhiteSpace(dto.ChangeType)) return ApiResult.Fail("请选择变更类型");
        if (string.IsNullOrWhiteSpace(dto.Reason)) return ApiResult.Fail("变更原因不能为空");
        if (string.IsNullOrWhiteSpace(dto.Proposal)) return ApiResult.Fail("变更方案不能为空");

        var projectExists = await _db.Projects.AnyAsync(p => p.Id == dto.ProjectId);
        if (!projectExists) return ApiResult.Fail("项目不存在");

        if (dto.Id == 0)
        {
            _db.ProjectChanges.Add(new ProjectChange
            {
                ProjectId = dto.ProjectId,
                ChangeTitle = dto.ChangeTitle.Trim(),
                ChangeType = dto.ChangeType,
                Reason = dto.Reason,
                Proposal = dto.Proposal,
                Impact = dto.Impact ?? "",
                ApplyUserId = applyUserId,
                ApplyUserName = applyUserName,
                Status = (int)ChangeStatusEnum.Pending
            });
        }
        else
        {
            var change = await _db.ProjectChanges.FindAsync(dto.Id);
            if (change == null) return ApiResult.Fail("变更单不存在");
            if (change.Status != (int)ChangeStatusEnum.Pending)
                return ApiResult.Fail("已审批的变更单不可编辑");

            change.ProjectId = dto.ProjectId;
            change.ChangeTitle = dto.ChangeTitle.Trim();
            change.ChangeType = dto.ChangeType;
            change.Reason = dto.Reason;
            change.Proposal = dto.Proposal;
            change.Impact = dto.Impact ?? "";
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("变更单保存成功");
    }

    public async Task<ApiResult> DeleteChangeAsync(long id)
    {
        var change = await _db.ProjectChanges.FindAsync(id);
        if (change == null) return ApiResult.Fail("变更单不存在");
        if (change.Status == (int)ChangeStatusEnum.Approved)
            return ApiResult.Fail("已通过的变更单不可删除");

        _db.ProjectChanges.Remove(change);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<ChangeDto>>> GetChangePageAsync(PageQuery dto, long? projectId, int? status)
    {
        var query = _db.ProjectChanges.AsQueryable();

        if (projectId.HasValue)
            query = query.Where(c => c.ProjectId == projectId.Value);
        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var kw = dto.Keyword.Trim();
            query = query.Where(c => c.ChangeTitle.Contains(kw) || c.Reason.Contains(kw));
        }

        var total = await query.CountAsync();

        var list = await query
            .OrderByDescending(c => c.CreateTime)
            .Skip(dto.Skip)
            .Take(dto.PageSize)
            .Select(c => new ChangeDto
            {
                Id = c.Id,
                ProjectId = c.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == c.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                ChangeTitle = c.ChangeTitle,
                ChangeType = c.ChangeType,
                Reason = c.Reason,
                Proposal = c.Proposal,
                Impact = c.Impact,
                ApplyUserId = c.ApplyUserId,
                ApplyUserName = c.ApplyUserName,
                Status = c.Status,
                AuditRemark = c.AuditRemark,
                CreateTime = c.CreateTime,
                AuditTime = c.AuditTime
            })
            .ToListAsync();

        return ApiResult<PageResult<ChangeDto>>.Ok(new PageResult<ChangeDto> { Total = total, List = list });
    }

    public async Task<ApiResult> AuditChangeAsync(ChangeAuditDto dto, long auditUserId)
    {
        if (dto.AuditStatus is not (1 or 2)) return ApiResult.Fail("审批结论不合法");

        var change = await _db.ProjectChanges.FindAsync(dto.Id);
        if (change == null) return ApiResult.Fail("变更单不存在");
        if (change.Status != (int)ChangeStatusEnum.Pending)
            return ApiResult.Fail("该变更单已审批，不可重复操作");

        if (dto.AuditStatus == 2 && string.IsNullOrWhiteSpace(dto.AuditRemark))
            return ApiResult.Fail("驳回时必须填写审批意见");

        change.Status = dto.AuditStatus == 1
            ? (int)ChangeStatusEnum.Approved
            : (int)ChangeStatusEnum.Rejected;
        change.AuditRemark = dto.AuditRemark ?? "";
        change.AuditUserId = auditUserId;
        change.AuditTime = DateTime.Now;

        await _db.SaveChangesAsync();
        return ApiResult.Ok("审批完成");
    }

    public async Task<ApiResult> CancelChangeAsync(long id, long userId)
    {
        var change = await _db.ProjectChanges.FindAsync(id);
        if (change == null) return ApiResult.Fail("变更单不存在");
        if (change.ApplyUserId != userId) return ApiResult.Fail("仅申请人可撤销");
        if (change.Status != (int)ChangeStatusEnum.Pending)
            return ApiResult.Fail("仅待审批状态可撤销");

        change.Status = (int)ChangeStatusEnum.Canceled;
        await _db.SaveChangesAsync();
        return ApiResult.Ok("已撤销");
    }
}
