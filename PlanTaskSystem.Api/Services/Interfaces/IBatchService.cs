using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>批次管理</summary>
public interface IBatchService
{
    Task<ApiResult> SaveAsync(BatchSaveDto dto);

    Task<ApiResult> DeleteAsync(long id);

    Task<ApiResult<PageResult<BatchDto>>> GetPageAsync(PageQuery query, long? projectId, int? status);
}
