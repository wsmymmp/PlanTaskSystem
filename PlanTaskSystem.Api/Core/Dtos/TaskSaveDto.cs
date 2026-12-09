namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 任务新增 / 编辑入参
/// </summary>
public class TaskSaveDto
{
    public long Id { get; set; }

    public string TaskTitle { get; set; } = string.Empty;

    public long? ProjectId { get; set; }

    public long UserId { get; set; }

    public List<long>? TagIds { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    /// <summary>优先级：1 低 2 中 3 高</summary>
    public int Priority { get; set; } = 1;

    /// <summary>进度 %（0~100）</summary>
    public int Progress { get; set; }

    /// <summary>关联里程碑</summary>
    public long? MilestoneId { get; set; }

    /// <summary>前置任务 ID（甘特图依赖，允许多个）</summary>
    public List<long>? PredecessorIds { get; set; }

    /// <summary>预估工时（小时）</summary>
    public double EstimateHours { get; set; }

    /// <summary>调整内容（编辑时写入变更日志）</summary>
    public string? ChangeContent { get; set; }

    /// <summary>调整原因</summary>
    public string? ChangeReason { get; set; }
}
