namespace PlanTaskSystem.Api.Core.Enums;

/// <summary>
/// 项目变更单状态
/// </summary>
public enum ChangeStatusEnum
{
    /// <summary>待审批</summary>
    Pending = 0,

    /// <summary>已通过</summary>
    Approved = 1,

    /// <summary>已驳回</summary>
    Rejected = 2,

    /// <summary>已撤销</summary>
    Canceled = 3
}
