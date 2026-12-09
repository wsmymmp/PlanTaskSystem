namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 生产 / 交付批次（面向 ERP、MES 场景的批次跟踪）
/// </summary>
public class Batch
{
    public long Id { get; set; }

    public string BatchNo { get; set; } = string.Empty;

    public long ProjectId { get; set; }

    public long? TaskId { get; set; }

    public int PlanQty { get; set; }

    public int DoneQty { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    /// <summary>0 待生产 1 生产中 2 已完成 3 已暂停</summary>
    public int Status { get; set; }

    public string? Remark { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
