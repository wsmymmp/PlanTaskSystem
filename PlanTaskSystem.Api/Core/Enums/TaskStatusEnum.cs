namespace PlanTaskSystem.Api.Core.Enums;

/// <summary>
/// 任务状态
/// </summary>
public enum TaskStatusEnum
{
    /// <summary>待开始</summary>
    WaitStart = 0,

    /// <summary>进行中</summary>
    Running = 1,

    /// <summary>已完成</summary>
    Finished = 2,

    /// <summary>逾期</summary>
    Overdue = 3
}
