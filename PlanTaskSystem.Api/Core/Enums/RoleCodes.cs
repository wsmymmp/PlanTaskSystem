namespace PlanTaskSystem.Api.Core.Enums;

/// <summary>
/// 角色编码与显示名（前端菜单、后端 [Authorize(Roles=...)] 共用一套口径）
/// </summary>
public static class RoleCodes
{
    public const string Admin = "admin";
    public const string Manager = "manager";
    public const string Member = "member";

    private static readonly Dictionary<string, string> Names = new()
    {
        { Admin, "系统管理员" },
        { Manager, "项目经理" },
        { Member, "普通成员" }
    };

    public static bool IsValid(string? code) => code != null && Names.ContainsKey(code);

    public static string GetName(string? code) => Names.GetValueOrDefault(code ?? "", "未知角色");
}
