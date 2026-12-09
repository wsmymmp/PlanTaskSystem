using PlanTaskSystem.Api.Extensions;

namespace PlanTaskSystem.Api.Middleware;

/// <summary>
/// 审计中间件：对所有写操作（POST/PUT/DELETE）自动记录操作人、路径与结果码。
/// 说明：不记录请求体，避免密码等敏感字段落库。
/// </summary>
public class AuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditMiddleware> _logger;

    public AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IServiceScopeFactory scopeFactory)
    {
        await _next(context);

        if (!ShouldAudit(context.Request))
            return;

        try
        {
            using var scope = scopeFactory.CreateScope();
            var audit = scope.ServiceProvider.GetRequiredService<Services.Interfaces.IAuditService>();

            var path = context.Request.Path.Value ?? "";
            var segments = path.Trim('/').Split('/');
            var module = segments.Length > 1 ? segments[1] : "api";

            var query = context.Request.QueryString.Value ?? "";
            if (query.Length > 300) query = query[..300] + "...";

            await audit.AddAsync(
                module,
                $"{context.Request.Method} {path}",
                context.User.GetUserId(),
                string.IsNullOrEmpty(context.User.GetRealName()) ? "匿名用户" : context.User.GetRealName(),
                context.User.GetRoleCode(),
                context.Response.StatusCode,
                query,
                context.Connection.RemoteIpAddress?.ToString());
        }
        catch (Exception ex)
        {
            // 审计失败不能影响业务响应
            _logger.LogWarning(ex, "写入审计日志失败：{Path}", context.Request.Path);
        }
    }

    private static bool ShouldAudit(HttpRequest request)
    {
        if (!request.Path.HasValue || !request.Path.Value!.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
            return false;

        // 登录接口跳过（避免记录登录参数），探活接口本来就不是写操作
        if (request.Path.Value!.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase))
            return false;

        return request.Method is "POST" or "PUT" or "PATCH" or "DELETE";
    }
}
