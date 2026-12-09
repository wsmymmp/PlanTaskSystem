using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>项目预算</summary>
public interface IBudgetService
{
    Task<ApiResult> SaveAsync(BudgetSaveDto dto);

    Task<ApiResult> DeleteAsync(long id);

    Task<ApiResult<PageResult<BudgetDto>>> GetPageAsync(PageQuery query, long? projectId);

    Task<ApiResult<BudgetSummaryDto>> GetSummaryAsync(long projectId);
}
