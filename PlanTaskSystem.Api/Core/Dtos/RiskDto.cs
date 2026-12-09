namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 风险台账入参
/// </summary>
public class RiskSaveDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = "进度";

    public int Probability { get; set; } = 3;

    public int Impact { get; set; } = 3;

    public long OwnerUserId { get; set; }

    /// <summary>0 已识别 1 应对中 2 已关闭</summary>
    public int Status { get; set; }

    public string? Mitigation { get; set; }
}

/// <summary>
/// 风险台账列表项
/// </summary>
public class RiskDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public int Probability { get; set; }

    public int Impact { get; set; }

    public int Level { get; set; }

    /// <summary>低 / 中 / 高 / 严重</summary>
    public string LevelName { get; set; } = string.Empty;

    public long OwnerUserId { get; set; }

    public string OwnerName { get; set; } = string.Empty;

    public int Status { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public string? Mitigation { get; set; }

    public DateTime? CloseDate { get; set; }

    public DateTime CreateTime { get; set; }
}
