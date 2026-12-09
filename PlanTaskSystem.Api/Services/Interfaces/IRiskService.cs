using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>项目风险台账</summary>
public interface IRiskService
{
    Task<ApiResult> SaveAsync(RiskSaveDto dto);

    Task<ApiResult> DeleteAsync(long id);

    Task<ApiResult<PageResult<RiskDto>>> GetPageAsync(PageQuery query, long? projectId, int? status, string? level);
}
