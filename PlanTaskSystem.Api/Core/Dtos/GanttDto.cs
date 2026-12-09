namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 甘特图任务条（含依赖与关键路径标记）
/// </summary>
public class GanttTaskDto
{
    public long Id { get; set; }

    public string TaskTitle { get; set; } = string.Empty;

    public long? ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public long UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public int Progress { get; set; }

    public int Status { get; set; }

    public int Priority { get; set; }

    public long? MilestoneId { get; set; }

    public string MilestoneName { get; set; } = string.Empty;

    /// <summary>前置任务 ID 列表（前端据此画依赖箭头）</summary>
    public List<long> PredecessorIds { get; set; } = new();

    /// <summary>是否位于关键路径（延长会直接推迟项目结束）</summary>
    public bool IsCritical { get; set; }

    public double EstimateHours { get; set; }

    /// <summary>工期（天，含首尾）</summary>
    public double DurationDays { get; set; }
}

/// <summary>
/// 甘特图整体数据
/// </summary>
public class GanttResultDto
{
    public List<GanttTaskDto> Tasks { get; set; } = new();

    /// <summary>项目最早开始 / 最晚结束，用于时间轴刻度</summary>
    public DateTime? RangeStart { get; set; }

    public DateTime? RangeEnd { get; set; }

    /// <summary>关键路径任务 ID</summary>
    public List<long> CriticalPathIds { get; set; } = new();
}
