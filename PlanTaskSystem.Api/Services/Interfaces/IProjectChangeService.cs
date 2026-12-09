using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 项目变更管理服务
/// </summary>
public interface IProjectChangeService
{
    Task<ApiResult> SaveChangeAsync(ChangeSaveDto dto, long applyUserId, string applyUserName);

    Task<ApiResult> DeleteChangeAsync(long id);

    Task<ApiResult<PageResult<ChangeDto>>> GetChangePageAsync(PageQuery dto, long? projectId, int? status);

    Task<ApiResult> AuditChangeAsync(ChangeAuditDto dto, long auditUserId);

    Task<ApiResult> CancelChangeAsync(long id, long userId);
}
