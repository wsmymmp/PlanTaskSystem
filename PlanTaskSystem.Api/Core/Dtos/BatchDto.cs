namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 批次入参
/// </summary>
public class BatchSaveDto
{
    public long Id { get; set; }

    public string BatchNo { get; set; } = string.Empty;

    public long ProjectId { get; set; }

    public long? TaskId { get; set; }

    public int PlanQty { get; set; }

    public int DoneQty { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int Status { get; set; }

    public string? Remark { get; set; }
}

/// <summary>
/// 批次列表项
/// </summary>
public class BatchDto
{
    public long Id { get; set; }

    public string BatchNo { get; set; } = string.Empty;

    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public long? TaskId { get; set; }

    public string TaskTitle { get; set; } = string.Empty;

    public int PlanQty { get; set; }

    public int DoneQty { get; set; }

    /// <summary>完成率 %</summary>
    public int Progress { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int Status { get; set; }

    public string? Remark { get; set; }
}
