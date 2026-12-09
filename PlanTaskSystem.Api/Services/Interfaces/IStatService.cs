using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 汇总大屏统计服务
/// </summary>
public interface IStatService
{
    Task<BoardSummaryDto> GetBoardSummaryAsync();
}
