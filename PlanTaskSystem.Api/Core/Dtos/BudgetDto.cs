namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 预算科目入参
/// </summary>
public class BudgetSaveDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string Category { get; set; } = "人力";

    public double BudgetAmount { get; set; }

    public double ActualAmount { get; set; }

    public string? Remark { get; set; }
}

/// <summary>
/// 预算科目列表项
/// </summary>
public class BudgetDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public double BudgetAmount { get; set; }

    /// <summary>实际发生额（人力科目按已审批工时自动汇总）</summary>
    public double ActualAmount { get; set; }

    /// <summary>预算使用率 %</summary>
    public int UsageRate { get; set; }

    public string? Remark { get; set; }
}

/// <summary>
/// 项目预算汇总
/// </summary>
public class BudgetSummaryDto
{
    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public double BudgetTotal { get; set; }

    public double ActualTotal { get; set; }

    /// <summary>已审批工时折算的人工成本</summary>
    public double LaborCost { get; set; }

    public int UsageRate { get; set; }

    public List<BudgetDto> Items { get; set; } = new();
}
