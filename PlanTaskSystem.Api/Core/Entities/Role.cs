namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 角色：Code 与 JWT 中的 role 声明一致；Permissions 为菜单权限码，逗号分隔
/// </summary>
public class Role
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>菜单权限码，逗号分隔，如 dashboard,project,task,gantt</summary>
    public string Permissions { get; set; } = string.Empty;

    public int Sort { get; set; }

    /// <summary>1 内置角色（不允许删除）</summary>
    public int IsBuiltin { get; set; }

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
