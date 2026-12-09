namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 登录成功返回的 Token 信息
/// </summary>
public class TokenResultDto
{
    public string Token { get; set; } = string.Empty;

    public long UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string RealName { get; set; } = string.Empty;

    /// <summary>角色编码，前端据此做菜单与按钮级权限控制</summary>
    public string RoleCode { get; set; } = "member";

    public string RoleName { get; set; } = string.Empty;

    /// <summary>Token 过期时间</summary>
    public DateTime ExpireTime { get; set; }
}
