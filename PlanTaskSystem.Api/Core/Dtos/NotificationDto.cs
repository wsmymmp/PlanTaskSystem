namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 站内通知列表项
/// </summary>
public class NotificationDto
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Type { get; set; } = "system";

    public int IsRead { get; set; }

    public string? Link { get; set; }

    public DateTime CreateTime { get; set; }
}
