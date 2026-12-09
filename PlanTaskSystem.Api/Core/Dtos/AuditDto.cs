namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 审计日志列表项
/// </summary>
public class AuditLogDto
{
    public long Id { get; set; }

    public string Module { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public long OperatorId { get; set; }

    public string OperatorName { get; set; } = string.Empty;

    public string? RoleCode { get; set; }

    public int StatusCode { get; set; }

    public string? Detail { get; set; }

    public string? Ip { get; set; }

    public DateTime CreateTime { get; set; }
}
