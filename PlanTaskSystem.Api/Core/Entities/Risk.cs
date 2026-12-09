namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 项目风险台账：概率 × 影响 计算风险等级，跟踪应对措施与关闭情况
/// </summary>
public class Risk
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>风险类别：进度 / 成本 / 质量 / 资源 / 技术 / 其他</summary>
    public string Category { get; set; } = "进度";

    /// <summary>发生概率 1~5</summary>
    public int Probability { get; set; } = 3;

    /// <summary>影响程度 1~5</summary>
    public int Impact { get; set; } = 3;

    /// <summary>风险等级 = 概率 × 影响：1~4 低 / 5~9 中 / 10~15 高 / 16~25 严重</summary>
    public int Level { get; set; } = 9;

    public long OwnerUserId { get; set; }

    /// <summary>0 已识别 1 应对中 2 已关闭</summary>
    public int Status { get; set; }

    /// <summary>应对措施</summary>
    public string? Mitigation { get; set; }

    public DateTime? CloseDate { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
