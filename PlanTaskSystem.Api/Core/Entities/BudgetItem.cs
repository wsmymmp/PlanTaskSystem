namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 项目预算科目：人力 / 采购 / 差旅 / 外包 / 其他，实际发生额由工时与费用回写
/// </summary>
public class BudgetItem
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    /// <summary>预算科目</summary>
    public string Category { get; set; } = "人力";

    /// <summary>预算金额（元）</summary>
    public double BudgetAmount { get; set; }

    /// <summary>实际发生额（元），人工成本按已审批工时自动累加</summary>
    public double ActualAmount { get; set; }

    public string? Remark { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
