namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 登录入参
/// </summary>
public class LoginDto
{
    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
