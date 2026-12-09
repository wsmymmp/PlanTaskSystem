namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 操作审计日志：由中间件对写操作（POST/PUT/DELETE）自动记录
/// </summary>
public class AuditLog
{
    public long Id { get; set; }

    /// <summary>业务模块（取自路由第一段）</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>请求方法与路径</summary>
    public string Action { get; set; } = string.Empty;

    public long OperatorId { get; set; }

    public string OperatorName { get; set; } = string.Empty;

    public string? RoleCode { get; set; }

    public int StatusCode { get; set; }

    public string? Detail { get; set; }

    public string? Ip { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;
}
