namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 日程提醒表
/// </summary>
public class TaskRemind
{
    public long Id { get; set; }

    public long TaskId { get; set; }

    /// <summary>1 时间交付 2 内部待审</summary>
    public int RemindType { get; set; }

    public string? RemindContent { get; set; }

    public int RemindPercent { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;
}
