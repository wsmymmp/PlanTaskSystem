using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 认证登录与当前用户信息
/// </summary>
[ApiController]
[Route("api/auth")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;

    public AuthController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>账号密码登录，返回 JWT Token 与角色</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ApiResult<TokenResultDto>> Login([FromBody] LoginDto dto)
    {
        return await _userService.LoginAsync(dto);
    }

    /// <summary>当前登录用户信息（含角色，用于前端刷新权限）</summary>
    [HttpGet("profile")]
    public async Task<ApiResult<ProfileDto>> Profile()
    {
        return await _userService.GetProfileAsync(User.GetUserId());
    }
}
