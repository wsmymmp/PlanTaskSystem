namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 团队列表项
/// </summary>
public class TeamDto
{
    public long Id { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public string? TeamDesc { get; set; }

    public long CreateUserId { get; set; }

    public string CreateRealName { get; set; } = "";
}

/// <summary>
/// 团队新增 / 编辑入参
/// </summary>
public class TeamSaveDto
{
    public long Id { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public string? TeamDesc { get; set; }
}

/// <summary>
/// 团队成员项
/// </summary>
public class TeamMemberDto
{
    public long TeamId { get; set; }

    public long UserId { get; set; }

    /// <summary>0 成员 1 负责人</summary>
    public int Role { get; set; }

    public string RealName { get; set; } = "";
}
