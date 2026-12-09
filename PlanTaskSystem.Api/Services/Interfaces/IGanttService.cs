using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>甘特图：任务条 + 依赖关系 + 关键路径</summary>
public interface IGanttService
{
    Task<ApiResult<GanttResultDto>> GetGanttAsync(long? projectId, long userId);
}
