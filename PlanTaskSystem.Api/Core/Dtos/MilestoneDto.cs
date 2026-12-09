namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 里程碑入参
/// </summary>
public class MilestoneSaveDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime PlanDate { get; set; }

    public DateTime? ActualDate { get; set; }

    /// <summary>0 未开始 1 进行中 2 已完成 3 延期</summary>
    public int Status { get; set; }

    public long OwnerUserId { get; set; }

    public string? Remark { get; set; }
}

/// <summary>
/// 里程碑列表项
/// </summary>
public class MilestoneDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public DateTime PlanDate { get; set; }

    public DateTime? ActualDate { get; set; }

    public int Status { get; set; }

    public long OwnerUserId { get; set; }

    public string OwnerName { get; set; } = string.Empty;

    public string? Remark { get; set; }

    /// <summary>关联任务数 / 已完成任务数</summary>
    public int TaskCount { get; set; }

    public int DoneTaskCount { get; set; }

    /// <summary>是否已逾期未完成</summary>
    public bool IsOverdue { get; set; }
}
