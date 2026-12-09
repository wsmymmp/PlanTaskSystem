namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 工作台首页统计看板
/// </summary>
public class DashboardStatDto
{
    /// <summary>今日待办</summary>
    public int TodayTodo { get; set; }

    /// <summary>进行中任务</summary>
    public int RunningTask { get; set; }

    /// <summary>逾期任务</summary>
    public int OverdueTask { get; set; }

    /// <summary>时间冲突任务</summary>
    public int ConflictTask { get; set; }
}
