using System.Security.Claims;

namespace PlanTaskSystem.Api.Extensions;

/// <summary>
/// 从 JWT 声明中读取当前用户信息的统一入口（避免每个控制器各写一份解析逻辑）
/// </summary>
public static class ClaimsExtensions
{
    public static long GetUserId(this ClaimsPrincipal user)
    {
        return long.TryParse(user.FindFirstValue("userId"), out var id) ? id : 0;
    }

    public static string GetRealName(this ClaimsPrincipal user)
    {
        return user.FindFirstValue("realName") ?? "";
    }

    public static string GetRoleCode(this ClaimsPrincipal user)
    {
        return user.FindFirstValue("role") ?? "";
    }
}
