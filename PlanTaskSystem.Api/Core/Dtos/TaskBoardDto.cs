namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 任务状态拖拽更新入参
/// </summary>
public class TaskStatusUpdateDto
{
    public long Id { get; set; }

    /// <summary>0 待开始 1 进行中 2 已完成（逾期由系统判定，不可直接拖拽设置）</summary>
    public int Status { get; set; }

    /// <summary>调整原因（写入变更记录）</summary>
    public string? ChangeReason { get; set; }
}

/// <summary>
/// 看板卡片展示项
/// </summary>
public class TaskBoardDto
{
    public long Id { get; set; }

    public string TaskTitle { get; set; } = string.Empty;

    public long? ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public long UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public int Status { get; set; }

    public int Priority { get; set; }

    public int Progress { get; set; }

    public int IsTimeConflict { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }
}
