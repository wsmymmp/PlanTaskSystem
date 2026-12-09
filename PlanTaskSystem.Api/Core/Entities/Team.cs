namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 团队表
/// </summary>
public class Team
{
    public long Id { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public string? TeamDesc { get; set; }

    public long CreateUserId { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
