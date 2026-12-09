namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 站内通知：变更提交、工时审批结果、风险升级等事件推送给相关人
/// </summary>
public class Notification
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    /// <summary>类型：worklog / change / risk / system</summary>
    public string Type { get; set; } = "system";

    public int IsRead { get; set; }

    /// <summary>前端跳转路径</summary>
    public string? Link { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;
}
