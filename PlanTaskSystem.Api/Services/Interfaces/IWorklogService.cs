using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>工时填报与审批</summary>
public interface IWorklogService
{
    Task<ApiResult> SaveAsync(WorklogSaveDto dto, long operUserId);

    Task<ApiResult> DeleteAsync(long id, long operUserId);

    Task<ApiResult> AuditAsync(WorklogAuditDto dto, long auditUserId);

    Task<ApiResult<PageResult<WorklogDto>>> GetPageAsync(PageQuery query, long? projectId, long? userId, int? status, DateTime? start, DateTime? end);

    Task<ApiResult<WorklogStatDto>> GetStatAsync(long? projectId, DateTime? start, DateTime? end);
}
