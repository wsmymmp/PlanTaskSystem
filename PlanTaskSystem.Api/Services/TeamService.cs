using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 团队管理实现
/// </summary>
public class TeamService : ITeamService
{
    private readonly AppDbContext _db;

    public TeamService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult> SaveTeamAsync(TeamSaveDto dto, long operUserId)
    {
        if (string.IsNullOrWhiteSpace(dto.TeamName))
            return ApiResult.Fail("团队名称不能为空");
        if (dto.TeamName.Length > 50)
            return ApiResult.Fail("团队名称不能超过 50 字");

        if (dto.Id == 0)
        {
            var nameExists = await _db.Teams.AnyAsync(t => t.TeamName == dto.TeamName.Trim());
            if (nameExists) return ApiResult.Fail("团队名称已存在");

            _db.Teams.Add(new Team
            {
                TeamName = dto.TeamName.Trim(),
                TeamDesc = dto.TeamDesc,
                CreateUserId = operUserId
            });
        }
        else
        {
            var team = await _db.Teams.FindAsync(dto.Id);
            if (team == null) return ApiResult.Fail("团队不存在");

            team.TeamName = dto.TeamName.Trim();
            team.TeamDesc = dto.TeamDesc;
            team.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("团队保存成功");
    }

    public async Task<ApiResult> DeleteTeamAsync(long id)
    {
        var team = await _db.Teams.FindAsync(id);
        if (team == null) return ApiResult.Fail("团队不存在");

        var projectCount = await _db.Projects.CountAsync(p => p.TeamId == id);
        if (projectCount > 0)
            return ApiResult.Fail($"仍有 {projectCount} 个项目归属该团队，请先调整项目所属团队");

        var members = await _db.TeamUsers.Where(tu => tu.TeamId == id).ToListAsync();
        _db.TeamUsers.RemoveRange(members);
        _db.Teams.Remove(team);

        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<TeamDto>>> GetTeamPageAsync(PageQuery dto)
    {
        var query = _db.Teams.AsQueryable();

        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var kw = dto.Keyword.Trim();
            query = query.Where(t => t.TeamName.Contains(kw));
        }

        var total = await query.CountAsync();
        var list = await query
            .OrderByDescending(t => t.UpdateTime)
            .Skip(dto.Skip)
            .Take(dto.PageSize)
            .Select(t => new TeamDto
            {
                Id = t.Id,
                TeamName = t.TeamName,
                TeamDesc = t.TeamDesc,
                CreateUserId = t.CreateUserId,
                CreateRealName = _db.SysUsers.Where(u => u.Id == t.CreateUserId).Select(u => u.RealName).FirstOrDefault() ?? ""
            })
            .ToListAsync();

        return ApiResult<PageResult<TeamDto>>.Ok(new PageResult<TeamDto> { Total = total, List = list });
    }

    public async Task<ApiResult> AddTeamMemberAsync(long teamId, long userId, int role)
    {
        if (!await _db.Teams.AnyAsync(t => t.Id == teamId)) return ApiResult.Fail("团队不存在");
        if (!await _db.SysUsers.AnyAsync(u => u.Id == userId)) return ApiResult.Fail("用户不存在");
        if (role is not (0 or 1)) return ApiResult.Fail("成员角色不合法");

        var exist = await _db.TeamUsers.AnyAsync(tu => tu.TeamId == teamId && tu.UserId == userId);
        if (exist) return ApiResult.Fail("该成员已在团队内");

        _db.TeamUsers.Add(new TeamUser { TeamId = teamId, UserId = userId, Role = role });
        await _db.SaveChangesAsync();
        return ApiResult.Ok("添加成员成功");
    }

    public async Task<ApiResult> RemoveTeamMemberAsync(long teamId, long userId)
    {
        var member = await _db.TeamUsers.FirstOrDefaultAsync(tu => tu.TeamId == teamId && tu.UserId == userId);
        if (member == null) return ApiResult.Fail("成员不存在");

        _db.TeamUsers.Remove(member);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("移除成员成功");
    }

    public async Task<ApiResult<List<TeamMemberDto>>> GetTeamMemberList(long teamId)
    {
        var list = await _db.TeamUsers
            .Where(tu => tu.TeamId == teamId)
            .Select(tu => new TeamMemberDto
            {
                TeamId = tu.TeamId,
                UserId = tu.UserId,
                Role = tu.Role,
                RealName = _db.SysUsers.Where(u => u.Id == tu.UserId).Select(u => u.RealName).FirstOrDefault() ?? ""
            })
            .ToListAsync();

        return ApiResult<List<TeamMemberDto>>.Ok(list);
    }
}
