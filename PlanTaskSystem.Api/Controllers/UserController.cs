using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 人员管理（查询对所有登录用户开放，供任务指派下拉使用；增删改仅管理员）
/// </summary>
[ApiController]
[Route("api/user")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService _service;

    public UserController(IUserService service)
    {
        _service = service;
    }

    /// <summary>新增 / 编辑人员（仅管理员）</summary>
    [HttpPost("save")]
    [Authorize(Roles = "admin")]
    public async Task<ApiResult> Save([FromBody] UserSaveDto dto)
    {
        return await _service.SaveUserAsync(dto, User.GetUserId());
    }

    /// <summary>删除人员（仅管理员）</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteUserAsync(id, User.GetUserId());
    }

    /// <summary>人员分页列表（支持关键字与角色筛选）</summary>
    [HttpGet("page")]
    public async Task<ApiResult<PageResult<UserDto>>> Page([FromQuery] PageQuery dto, [FromQuery] string? roleCode)
    {
        return await _service.GetUserPageAsync(dto, roleCode);
    }
}
