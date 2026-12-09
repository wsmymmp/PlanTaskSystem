using PlanTaskSystem.Api.Core.Enums;

namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 任务表（工作日程分解的最小单元）
/// </summary>
public class TaskEntity
{
    public long Id { get; set; }

    public string TaskTitle { get; set; } = string.Empty;

    public long? ProjectId { get; set; }

    /// <summary>负责人</summary>
    public long UserId { get; set; }

    /// <summary>标签 ID，逗号分隔</summary>
    public string TagIds { get; set; } = "";

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public TaskStatusEnum Status { get; set; } = TaskStatusEnum.WaitStart;

    /// <summary>优先级</summary>
    public int Priority { get; set; } = 1;

    /// <summary>进度 %</summary>
    public int Progress { get; set; } = 0;

    public string? Remark { get; set; }

    /// <summary>0 无冲突 1 时间冲突</summary>
    public int IsTimeConflict { get; set; } = 0;

    /// <summary>关联里程碑</summary>
    public long? MilestoneId { get; set; }

    /// <summary>前置任务 ID，逗号分隔（甘特图依赖连线）</summary>
    public string PredecessorIds { get; set; } = "";

    /// <summary>预估工时（小时）</summary>
    public double EstimateHours { get; set; }

    /// <summary>同项目内的展示排序</summary>
    public int SortOrder { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
