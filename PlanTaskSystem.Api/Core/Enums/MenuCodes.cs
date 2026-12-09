namespace PlanTaskSystem.Api.Core.Enums;

/// <summary>
/// 菜单权限码目录：角色配置、前端菜单、接口返回共用一套口径
/// </summary>
public static class MenuCodes
{
    public record MenuItem(string Code, string Title, string Group);

    public static readonly List<MenuItem> Catalog = new()
    {
        new("dashboard", "工作台", "概览"),
        new("bigScreen", "汇总大屏", "概览"),
        new("project", "项目管理", "项目"),
        new("change", "变更管理", "项目"),
        new("task", "任务日程", "执行"),
        new("taskBoard", "任务看板", "执行"),
        new("gantt", "甘特图", "执行"),
        new("milestone", "里程碑", "执行"),
        new("worklog", "工时填报", "执行"),
        new("worklogAudit", "工时审批", "执行"),
        new("risk", "风险台账", "管控"),
        new("document", "文档库", "管控"),
        new("batch", "批次管理", "交付"),
        new("budget", "预算管理", "成本"),
        new("team", "团队管理", "组织"),
        new("user", "人员管理", "组织"),
        new("role", "角色权限", "组织"),
        new("tag", "标签管理", "组织"),
        new("audit", "审计日志", "系统"),
        new("export", "报表导出", "系统"),
        new("notification", "消息通知", "系统")
    };

    public static readonly List<string> AllCodes = Catalog.Select(x => x.Code).ToList();

    public static readonly string[] AdminPermissions = AllCodes.ToArray();

    public static readonly string[] ManagerPermissions =
    {
        "dashboard", "bigScreen", "project", "change", "task", "taskBoard", "gantt", "milestone",
        "worklog", "worklogAudit", "risk", "document", "batch", "budget", "team", "export", "notification"
    };

    public static readonly string[] MemberPermissions =
    {
        "dashboard", "project", "change", "task", "taskBoard", "gantt", "milestone",
        "worklog", "document", "batch", "team", "notification"
    };

    public static bool IsValid(string code) => AllCodes.Contains(code);

    public static List<string> Sanitize(IEnumerable<string>? codes)
    {
        if (codes == null) return new List<string>();
        return codes.Where(c => !string.IsNullOrWhiteSpace(c) && IsValid(c.Trim()))
            .Select(c => c.Trim())
            .Distinct()
            .ToList();
    }

    public static List<string> Split(string? permissions)
    {
        if (string.IsNullOrWhiteSpace(permissions)) return new List<string>();
        return permissions.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(IsValid)
            .Distinct()
            .ToList();
    }
}
