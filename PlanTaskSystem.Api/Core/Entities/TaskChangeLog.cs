namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 任务调整记录表
/// </summary>
public class TaskChangeLog
{
    public long Id { get; set; }

    public long TaskId { get; set; }

    public string TaskName { get; set; } = string.Empty;

    public string ChangeContent { get; set; } = string.Empty;

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public string? ChangeReason { get; set; }

    public long OperateUserId { get; set; }

    public DateTime OperateTime { get; set; } = DateTime.Now;
}
