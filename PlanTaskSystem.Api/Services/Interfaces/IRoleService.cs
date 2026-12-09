using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>RBAC 角色与菜单权限</summary>
public interface IRoleService
{
    Task<ApiResult<List<RoleDto>>> GetListAsync();

    Task<ApiResult> SaveAsync(RoleSaveDto dto);

    Task<ApiResult> DeleteAsync(long id);

    /// <summary>当前角色可见的菜单码</summary>
    Task<ApiResult<MyMenusDto>> GetMyMenusAsync(string roleCode);

    /// <summary>菜单权限目录（角色配置页勾选用）</summary>
    ApiResult<List<MenuPermissionDto>> GetMenuCatalog();
}
