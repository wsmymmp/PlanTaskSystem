using PlanTaskSystem.Api.Core.Enums;

namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 项目列表项
/// </summary>
public class ProjectDto
{
    public long Id { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string? ProjectCode { get; set; }

    public string? ProjectDesc { get; set; }

    public long OwnerUserId { get; set; }

    public string OwnerRealName { get; set; } = "";

    public long? TeamId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public ProjectStatusEnum Status { get; set; }

    public int Progress { get; set; }
}

/// <summary>
/// 项目新增 / 编辑入参
/// </summary>
public class ProjectSaveDto
{
    public long Id { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string? ProjectCode { get; set; }

    public string? ProjectDesc { get; set; }

    public long OwnerUserId { get; set; }

    public long? TeamId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public ProjectStatusEnum Status { get; set; }

    public int Progress { get; set; }
}
