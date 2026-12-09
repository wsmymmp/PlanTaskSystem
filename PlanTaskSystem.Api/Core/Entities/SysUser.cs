namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 人员表
/// </summary>
public class SysUser
{
    public long Id { get; set; }

    /// <summary>登录账号</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>真实姓名</summary>
    public string RealName { get; set; } = string.Empty;

    /// <summary>密码（BCrypt 加密）</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>角色：admin 系统管理员 / manager 项目经理 / member 普通成员</summary>
    public string RoleCode { get; set; } = "member";

    public string Avatar { get; set; } = "";

    public string? Phone { get; set; }

    public string? Email { get; set; }

    /// <summary>所属部门</summary>
    public string? DeptName { get; set; }

    /// <summary>标准工时单价（元/小时），用于人工成本核算</summary>
    public double HourlyRate { get; set; } = 100;

    /// <summary>0 禁用 1 正常</summary>
    public int Status { get; set; } = 1;

    public DateTime CreateTime { get; set; } = DateTime.Now;

    public DateTime UpdateTime { get; set; } = DateTime.Now;
}
