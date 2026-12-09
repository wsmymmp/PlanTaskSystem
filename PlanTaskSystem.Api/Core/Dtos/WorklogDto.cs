namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 工时填报入参
/// </summary>
public class WorklogSaveDto
{
    public long Id { get; set; }

    public long? TaskId { get; set; }

    public long? ProjectId { get; set; }

    public DateTime WorkDate { get; set; }

    public double Hours { get; set; }

    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// 工时审批入参
/// </summary>
public class WorklogAuditDto
{
    public long Id { get; set; }

    /// <summary>true 通过，false 驳回</summary>
    public bool Pass { get; set; }

    public string? Remark { get; set; }
}

/// <summary>
/// 工时列表项
/// </summary>
public class WorklogDto
{
    public long Id { get; set; }

    public long? TaskId { get; set; }

    public string TaskTitle { get; set; } = string.Empty;

    public long? ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public long UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public DateTime WorkDate { get; set; }

    public double Hours { get; set; }

    public string Content { get; set; } = string.Empty;

    public int Status { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public string? AuditRemark { get; set; }

    public string? AuditUserName { get; set; }

    public DateTime? AuditTime { get; set; }

    /// <summary>人工成本 = 工时 × 填报人时薪</summary>
    public double Cost { get; set; }

    public DateTime CreateTime { get; set; }
}

/// <summary>
/// 工时统计（按人 / 按项目）
/// </summary>
public class WorklogStatDto
{
    public double TotalHours { get; set; }

    public double ApprovedHours { get; set; }

    public double PendingHours { get; set; }

    public double LaborCost { get; set; }

    public List<WorklogStatItemDto> ByUser { get; set; } = new();

    public List<WorklogStatItemDto> ByProject { get; set; } = new();
}

public class WorklogStatItemDto
{
    public string Name { get; set; } = string.Empty;

    public double Hours { get; set; }

    public double Cost { get; set; }
}
