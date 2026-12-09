namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 项目里程碑：项目阶段验收节点，可关联任务
/// </summary>
public class Milestone
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>计划日期</summary>
    public DateTime PlanDate { get; set; }

    /// <summary>实际完成日期</summary>
    public DateTime? ActualDate { get; set; }

    /// <summary>0 未开始 1 进行中 2 已完成 3 延期</summary>
    public int Status { get; set; } = 0;

    public long OwnerUserId { get; set; }

    public string? Remark { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
