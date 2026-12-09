namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 工时填报：成员按任务 / 日期填写工时，项目经理审批后计入项目人力成本
/// </summary>
public class Worklog
{
    public long Id { get; set; }

    public long? TaskId { get; set; }

    public long? ProjectId { get; set; }

    /// <summary>填报人</summary>
    public long UserId { get; set; }

    /// <summary>工作日期</summary>
    public DateTime WorkDate { get; set; }

    /// <summary>工时（小时）</summary>
    public double Hours { get; set; }

    /// <summary>工作内容</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>0 待审批 1 已通过 2 已驳回</summary>
    public int Status { get; set; }

    public long? AuditUserId { get; set; }

    public string? AuditRemark { get; set; }

    public DateTime? AuditTime { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;
}
