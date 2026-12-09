using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>项目里程碑</summary>
public interface IMilestoneService
{
    Task<ApiResult> SaveAsync(MilestoneSaveDto dto);

    Task<ApiResult> DeleteAsync(long id);

    Task<ApiResult<PageResult<MilestoneDto>>> GetPageAsync(PageQuery query, long? projectId, int? status);
}
