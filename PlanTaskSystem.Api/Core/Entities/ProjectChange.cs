namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 项目变更单：记录项目范围 / 进度 / 资源 / 成本等变更申请与审批结论
/// </summary>
public class ProjectChange
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    /// <summary>变更标题</summary>
    public string ChangeTitle { get; set; } = string.Empty;

    /// <summary>变更类型：范围 / 进度 / 资源 / 成本 / 其他</summary>
    public string ChangeType { get; set; } = string.Empty;

    /// <summary>变更原因</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>变更方案 / 内容说明</summary>
    public string Proposal { get; set; } = string.Empty;

    /// <summary>影响评估：对范围、进度、成本、质量的影响说明</summary>
    public string Impact { get; set; } = string.Empty;

    /// <summary>申请人</summary>
    public long ApplyUserId { get; set; }

    public string ApplyUserName { get; set; } = string.Empty;

    /// <summary>0 待审批 1 已通过 2 已驳回 3 已撤销</summary>
    public int Status { get; set; } = 0;

    /// <summary>审批意见</summary>
    public string AuditRemark { get; set; } = string.Empty;

    public long? AuditUserId { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime? AuditTime { get; set; }
}
