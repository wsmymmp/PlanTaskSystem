using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Enums;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// RBAC：角色 + 菜单权限码；内置角色不可删除，权限可调整
/// </summary>
public class RoleService : IRoleService
{
    private readonly AppDbContext _db;

    public RoleService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult<List<RoleDto>>> GetListAsync()
    {
        var roles = await _db.Roles.OrderBy(r => r.Sort).ToListAsync();
        var counts = await _db.SysUsers
            .GroupBy(u => u.RoleCode)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToListAsync();

        var list = roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Code = r.Code,
            Name = r.Name,
            Description = r.Description,
            Permissions = MenuCodes.Split(r.Permissions),
            Sort = r.Sort,
            IsBuiltin = r.IsBuiltin,
            UserCount = counts.FirstOrDefault(c => c.Code == r.Code)?.Count ?? 0
        }).ToList();

        return ApiResult<List<RoleDto>>.Ok(list);
    }

    public async Task<ApiResult> SaveAsync(RoleSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Code)) return ApiResult.Fail("角色编码不能为空");
        if (!System.Text.RegularExpressions.Regex.IsMatch(dto.Code, "^[a-z][a-z0-9_]{1,19}$"))
            return ApiResult.Fail("角色编码需为 2~20 位小写字母或数字，且以字母开头");
        if (string.IsNullOrWhiteSpace(dto.Name)) return ApiResult.Fail("角色名称不能为空");
        if (dto.Name.Length > 30) return ApiResult.Fail("角色名称不能超过 30 字");

        var permissions = MenuCodes.Sanitize(dto.Permissions);
        if (permissions.Count == 0) return ApiResult.Fail("请至少勾选一个菜单权限");

        var code = dto.Code.Trim();
        if (await _db.Roles.AnyAsync(r => r.Code == code && r.Id != dto.Id))
            return ApiResult.Fail("角色编码已存在");

        if (dto.Id == 0)
        {
            _db.Roles.Add(new Core.Entities.Role
            {
                Code = code,
                Name = dto.Name.Trim(),
                Description = dto.Description,
                Permissions = string.Join(",", permissions),
                Sort = dto.Sort,
                IsBuiltin = 0
            });
        }
        else
        {
            var role = await _db.Roles.FindAsync(dto.Id);
            if (role == null) return ApiResult.Fail("角色不存在");

            // 内置角色不允许改编码，否则 JWT 里的 role 会与角色表脱钩
            if (role.IsBuiltin == 1 && !string.Equals(role.Code, code, StringComparison.Ordinal))
                return ApiResult.Fail("内置角色的编码不允许修改");

            role.Name = dto.Name.Trim();
            role.Description = dto.Description;
            role.Permissions = string.Join(",", permissions);
            role.Sort = dto.Sort;
            role.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("角色保存成功");
    }

    public async Task<ApiResult> DeleteAsync(long id)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role == null) return ApiResult.Fail("角色不存在");
        if (role.IsBuiltin == 1) return ApiResult.Fail("内置角色不允许删除");

        var userCount = await _db.SysUsers.CountAsync(u => u.RoleCode == role.Code);
        if (userCount > 0) return ApiResult.Fail($"仍有 {userCount} 名成员使用该角色，请先调整成员角色");

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<MyMenusDto>> GetMyMenusAsync(string roleCode)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Code == roleCode);

        var menus = role != null
            ? MenuCodes.Split(role.Permissions)
            : MenuCodes.MemberPermissions.ToList();

        return ApiResult<MyMenusDto>.Ok(new MyMenusDto { RoleCode = roleCode, Menus = menus });
    }

    public ApiResult<List<MenuPermissionDto>> GetMenuCatalog()
    {
        var list = MenuCodes.Catalog
            .Select(m => new MenuPermissionDto { Code = m.Code, Title = m.Title, Group = m.Group })
            .ToList();

        return ApiResult<List<MenuPermissionDto>>.Ok(list);
    }
}
