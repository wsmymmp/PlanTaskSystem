namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 变更单列表 / 详情
/// </summary>
public class ChangeDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string ChangeTitle { get; set; } = string.Empty;

    public string ChangeType { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string Proposal { get; set; } = string.Empty;

    public string Impact { get; set; } = string.Empty;

    public long ApplyUserId { get; set; }

    public string ApplyUserName { get; set; } = string.Empty;

    public int Status { get; set; }

    public string AuditRemark { get; set; } = string.Empty;

    public DateTime CreateTime { get; set; }

    public DateTime? AuditTime { get; set; }
}

/// <summary>
/// 变更单新增 / 编辑入参
/// </summary>
public class ChangeSaveDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string ChangeTitle { get; set; } = string.Empty;

    public string ChangeType { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string Proposal { get; set; } = string.Empty;

    public string Impact { get; set; } = string.Empty;
}

/// <summary>
/// 变更审批入参
/// </summary>
public class ChangeAuditDto
{
    public long Id { get; set; }

    /// <summary>1 通过 2 驳回</summary>
    public int AuditStatus { get; set; }

    public string AuditRemark { get; set; } = string.Empty;
}
