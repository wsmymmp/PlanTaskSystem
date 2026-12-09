using PlanTaskSystem.Api.Core.Enums;

namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 项目表
/// </summary>
public class Project
{
    public long Id { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string? ProjectCode { get; set; }

    public string? ProjectDesc { get; set; }

    /// <summary>项目负责人</summary>
    public long OwnerUserId { get; set; }

    public long? TeamId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public ProjectStatusEnum Status { get; set; } = ProjectStatusEnum.NotStart;

    /// <summary>进度 %</summary>
    public int Progress { get; set; } = 0;

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
