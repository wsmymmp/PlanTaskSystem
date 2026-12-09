using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>RBAC 角色权限</summary>
[ApiController]
[Route("api/role")]
[Authorize]
public class RoleController : ControllerBase
{
    private readonly IRoleService _service;

    public RoleController(IRoleService service)
    {
        _service = service;
    }

    /// <summary>角色列表（管理员）</summary>
    [HttpGet("list")]
    [Authorize(Roles = "admin")]
    public async Task<ApiResult<List<RoleDto>>> List()
    {
        return await _service.GetListAsync();
    }

    /// <summary>菜单权限目录（角色配置页用）</summary>
    [HttpGet("menus/catalog")]
    [Authorize(Roles = "admin")]
    public ApiResult<List<MenuPermissionDto>> Catalog()
    {
        return _service.GetMenuCatalog();
    }

    /// <summary>当前登录角色可访问的菜单（前端菜单渲染用）</summary>
    [HttpGet("menus/my")]
    public async Task<ApiResult<MyMenusDto>> MyMenus()
    {
        return await _service.GetMyMenusAsync(User.GetRoleCode());
    }

    [HttpPost("save")]
    [Authorize(Roles = "admin")]
    public async Task<ApiResult> Save([FromBody] RoleSaveDto dto)
    {
        return await _service.SaveAsync(dto);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteAsync(id);
    }
}
