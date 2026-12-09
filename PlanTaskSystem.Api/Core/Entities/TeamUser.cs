namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 团队成员表
/// </summary>
public class TeamUser
{
    public long Id { get; set; }

    public long TeamId { get; set; }

    public long UserId { get; set; }

    /// <summary>0 成员 1 负责人</summary>
    public int Role { get; set; } = 0;
}
