using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using BC = BCrypt.Net.BCrypt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Core.Enums;
using PlanTaskSystem.Api.Core.Options;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 人员管理与登录实现
/// </summary>
public class UserService : IUserService
{
    private static readonly Regex UserNameRegex = new("^[A-Za-z0-9_]{3,30}$", RegexOptions.Compiled);

    private readonly AppDbContext _db;
    private readonly JwtOptions _jwtOpt;

    public UserService(AppDbContext db, IOptions<JwtOptions> jwtOpt)
    {
        _db = db;
        _jwtOpt = jwtOpt.Value;
    }

    public async Task<ApiResult<TokenResultDto>> LoginAsync(LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) || string.IsNullOrWhiteSpace(dto.Password))
            return ApiResult<TokenResultDto>.Fail("请输入账号和密码");

        var user = await _db.SysUsers.FirstOrDefaultAsync(u => u.UserName == dto.UserName);

        // 统一错误文案，避免通过「账号不存在 / 密码错误」枚举账号
        const string invalidMsg = "账号或密码错误";
        if (user == null) return ApiResult<TokenResultDto>.Fail(invalidMsg);

        bool passwordOk;
        try
        {
            passwordOk = BC.Verify(dto.Password, user.Password);
        }
        catch (Exception)
        {
            passwordOk = false;
        }

        if (!passwordOk) return ApiResult<TokenResultDto>.Fail(invalidMsg);
        if (user.Status != 1) return ApiResult<TokenResultDto>.Fail("账号已被禁用，请联系管理员");

        var roleCode = RoleCodes.IsValid(user.RoleCode) ? user.RoleCode : RoleCodes.Member;
        var expireTime = DateTime.Now.AddMinutes(_jwtOpt.ExpireMinutes);

        var claims = new List<Claim>
        {
            new("userId", user.Id.ToString()),
            new("userName", user.UserName),
            new("realName", user.RealName),
            new("role", roleCode),
            new(ClaimTypes.NameIdentifier, user.Id.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOpt.SecretKey));
        var token = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: _jwtOpt.Issuer,
            audience: _jwtOpt.Audience,
            claims: claims,
            expires: expireTime.ToUniversalTime(),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));

        var result = new TokenResultDto
        {
            Token = token,
            UserId = user.Id,
            UserName = user.UserName,
            RealName = user.RealName,
            RoleCode = roleCode,
            RoleName = RoleCodes.GetName(roleCode),
            ExpireTime = expireTime
        };

        return ApiResult<TokenResultDto>.Ok(result, "登录成功");
    }

    public async Task<ApiResult<ProfileDto>> GetProfileAsync(long userId)
    {
        var user = await _db.SysUsers.FindAsync(userId);
        if (user == null) return ApiResult<ProfileDto>.Fail("用户不存在");

        var roleCode = RoleCodes.IsValid(user.RoleCode) ? user.RoleCode : RoleCodes.Member;
        return ApiResult<ProfileDto>.Ok(new ProfileDto
        {
            UserId = user.Id,
            UserName = user.UserName,
            RealName = user.RealName,
            RoleCode = roleCode,
            RoleName = RoleCodes.GetName(roleCode),
            Phone = user.Phone,
            Email = user.Email
        });
    }

    public async Task<ApiResult> SaveUserAsync(UserSaveDto dto, long operUserId)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) || !UserNameRegex.IsMatch(dto.UserName))
            return ApiResult.Fail("账号需为 3~30 位字母、数字或下划线");

        if (string.IsNullOrWhiteSpace(dto.RealName))
            return ApiResult.Fail("姓名不能为空");

        if (dto.RealName.Length > 30)
            return ApiResult.Fail("姓名过长");

        if (!RoleCodes.IsValid(dto.RoleCode))
            return ApiResult.Fail("角色不合法");

        if (dto.Status is not (0 or 1))
            return ApiResult.Fail("状态取值不合法");

        if (dto.Id == 0)
        {
            var exist = await _db.SysUsers.AnyAsync(u => u.UserName == dto.UserName);
            if (exist) return ApiResult.Fail("账号已存在");

            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                return ApiResult.Fail("新增用户必须设置至少 6 位密码");

            _db.SysUsers.Add(new SysUser
            {
                UserName = dto.UserName,
                RealName = dto.RealName,
                RoleCode = dto.RoleCode,
                Password = BC.HashPassword(dto.Password),
                Phone = dto.Phone,
                Email = dto.Email,
                DeptName = dto.DeptName,
                HourlyRate = dto.HourlyRate <= 0 ? 100 : dto.HourlyRate,
                Status = dto.Status
            });
        }
        else
        {
            var user = await _db.SysUsers.FindAsync(dto.Id);
            if (user == null) return ApiResult.Fail("用户不存在");

            // 登录账号不允许修改
            user.RealName = dto.RealName;
            user.RoleCode = dto.RoleCode;
            user.Phone = dto.Phone;
            user.Email = dto.Email;
            user.DeptName = dto.DeptName;
            user.HourlyRate = dto.HourlyRate <= 0 ? user.HourlyRate : dto.HourlyRate;
            user.Status = dto.Status;
            user.UpdateTime = DateTime.Now;

            if (!string.IsNullOrWhiteSpace(dto.Password))
            {
                if (dto.Password.Length < 6) return ApiResult.Fail("密码至少 6 位");
                user.Password = BC.HashPassword(dto.Password);
            }

            // 防止把最后一个管理员降级或禁用，导致系统无人可管理
            if (user.Id == operUserId && dto.RoleCode != RoleCodes.Admin)
            {
                var adminCount = await _db.SysUsers.CountAsync(u => u.RoleCode == RoleCodes.Admin && u.Status == 1);
                if (adminCount <= 1) return ApiResult.Fail("系统需保留至少一个可用的管理员账号");
            }
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("保存成功");
    }

    public async Task<ApiResult> DeleteUserAsync(long id, long operUserId)
    {
        if (id == operUserId) return ApiResult.Fail("不能删除当前登录账号");

        var user = await _db.SysUsers.FindAsync(id);
        if (user == null) return ApiResult.Fail("用户不存在");

        // 仍被任务 / 项目引用时拒绝删除，避免产生悬空数据
        var taskCount = await _db.Tasks.CountAsync(t => t.UserId == id);
        if (taskCount > 0) return ApiResult.Fail($"该用户仍有 {taskCount} 个任务，请先转派后再删除");

        var projectCount = await _db.Projects.CountAsync(p => p.OwnerUserId == id);
        if (projectCount > 0) return ApiResult.Fail($"该用户仍是 {projectCount} 个项目的负责人，请先变更负责人");

        _db.SysUsers.Remove(user);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<UserDto>>> GetUserPageAsync(PageQuery dto, string? roleCode)
    {
        var query = _db.SysUsers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var kw = dto.Keyword.Trim();
            query = query.Where(u => u.UserName.Contains(kw) || u.RealName.Contains(kw));
        }

        if (!string.IsNullOrWhiteSpace(roleCode))
            query = query.Where(u => u.RoleCode == roleCode);

        var total = await query.CountAsync();
        var list = await query
            .OrderByDescending(u => u.Id)
            .Skip(dto.Skip)
            .Take(dto.PageSize)
            .Select(x => new UserDto
            {
                Id = x.Id,
                UserName = x.UserName,
                RealName = x.RealName,
                RoleCode = x.RoleCode,
                Phone = x.Phone,
                Email = x.Email,
                DeptName = x.DeptName,
                HourlyRate = x.HourlyRate,
                Status = x.Status
            })
            .ToListAsync();

        foreach (var item in list)
            item.RoleName = RoleCodes.GetName(item.RoleCode);

        return ApiResult<PageResult<UserDto>>.Ok(new PageResult<UserDto> { Total = total, List = list });
    }
}
