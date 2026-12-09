namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 通用分组计数项
/// </summary>
public class NameCountDto
{
    public int Key { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Count { get; set; }
}

/// <summary>
/// 项目简要信息（大屏展示）
/// </summary>
public class ProjectBriefDto
{
    public long Id { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public int Status { get; set; }

    public int Progress { get; set; }
}

/// <summary>
/// 汇总大屏数据
/// </summary>
public class BoardSummaryDto
{
    /// <summary>项目总数</summary>
    public int ProjectCount { get; set; }

    /// <summary>进行中项目</summary>
    public int RunningProject { get; set; }

    /// <summary>已完成项目</summary>
    public int FinishedProject { get; set; }

    /// <summary>时间冲突任务数</summary>
    public int ConflictTask { get; set; }

    /// <summary>任务状态分组</summary>
    public List<NameCountDto> TaskGroups { get; set; } = new();

    /// <summary>变更单状态分组</summary>
    public List<NameCountDto> ChangeGroups { get; set; } = new();

    /// <summary>近期项目（按更新时间取前 8）</summary>
    public List<ProjectBriefDto> RecentProjects { get; set; } = new();
}
