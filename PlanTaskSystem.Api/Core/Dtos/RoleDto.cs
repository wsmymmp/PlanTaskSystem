namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 角色列表项
/// </summary>
public class RoleDto
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>菜单权限码列表</summary>
    public List<string> Permissions { get; set; } = new();

    public int Sort { get; set; }

    public int IsBuiltin { get; set; }

    /// <summary>该角色下的人数</summary>
    public int UserCount { get; set; }
}

/// <summary>
/// 角色入参
/// </summary>
public class RoleSaveDto
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<string> Permissions { get; set; } = new();

    public int Sort { get; set; }
}

/// <summary>
/// 可选菜单权限项（供角色配置页勾选）
/// </summary>
public class MenuPermissionDto
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Group { get; set; } = string.Empty;
}

/// <summary>
/// 当前用户可访问的菜单
/// </summary>
public class MyMenusDto
{
    public string RoleCode { get; set; } = string.Empty;

    public List<string> Menus { get; set; } = new();
}
