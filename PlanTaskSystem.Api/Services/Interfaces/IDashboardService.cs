using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 工作台看板服务
/// </summary>
public interface IDashboardService
{
    /// <summary>首页统计：今日待办 / 进行中 / 逾期 / 时间冲突</summary>
    Task<DashboardStatDto> GetHomeStat(long userId);

    /// <summary>周日历日程块</summary>
    Task<List<TaskCalendarDto>> GetWeekTask(DateTime start, DateTime end, long userId);

    /// <summary>今日任务清单</summary>
    Task<List<TaskEntity>> GetTodayTask(long userId);

    /// <summary>最近调整记录（分页）</summary>
    Task<PageResult<TaskChangeLog>> GetChangeLog(PageQuery dto);
}
