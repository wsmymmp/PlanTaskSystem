namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 用户列表项
/// </summary>
public class UserDto
{
    public long Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string RealName { get; set; } = string.Empty;

    public string RoleCode { get; set; } = "member";

    public string RoleName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? DeptName { get; set; }

    /// <summary>标准工时单价（元/小时）</summary>
    public double HourlyRate { get; set; }

    public int Status { get; set; }
}

/// <summary>
/// 用户新增 / 编辑入参
/// </summary>
public class UserSaveDto
{
    public long Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string RealName { get; set; } = string.Empty;

    /// <summary>新增时必填；编辑时为空表示不修改密码</summary>
    public string? Password { get; set; }

    /// <summary>角色编码：admin / manager / member</summary>
    public string RoleCode { get; set; } = "member";

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? DeptName { get; set; }

    public double HourlyRate { get; set; } = 100;

    public int Status { get; set; } = 1;
}

/// <summary>
/// 当前登录用户信息
/// </summary>
public class ProfileDto
{
    public long UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string RealName { get; set; } = string.Empty;

    public string RoleCode { get; set; } = "member";

    public string RoleName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }
}
