using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 团队管理与团队成员维护（增删改需项目经理及以上）
/// </summary>
[ApiController]
[Route("api/team")]
[Authorize]
public class TeamController : ControllerBase
{
    private readonly ITeamService _service;

    public TeamController(ITeamService service)
    {
        _service = service;
    }

    /// <summary>新增 / 编辑团队</summary>
    [HttpPost("save")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Save([FromBody] TeamSaveDto dto)
    {
        return await _service.SaveTeamAsync(dto, User.GetUserId());
    }

    /// <summary>删除团队（级联清空成员）</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteTeamAsync(id);
    }

    /// <summary>团队分页列表（支持关键字筛选）</summary>
    [HttpGet("page")]
    public async Task<ApiResult<PageResult<TeamDto>>> Page([FromQuery] PageQuery dto)
    {
        return await _service.GetTeamPageAsync(dto);
    }

    /// <summary>添加团队成员</summary>
    [HttpPost("member/add")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> AddMember([FromQuery] long teamId, [FromQuery] long userId, [FromQuery] int role)
    {
        return await _service.AddTeamMemberAsync(teamId, userId, role);
    }

    /// <summary>移除团队成员</summary>
    [HttpDelete("member")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> RemoveMember([FromQuery] long teamId, [FromQuery] long userId)
    {
        return await _service.RemoveTeamMemberAsync(teamId, userId);
    }

    /// <summary>团队成员列表</summary>
    [HttpGet("member/list")]
    public async Task<ApiResult<List<TeamMemberDto>>> MemberList([FromQuery] long teamId)
    {
        return await _service.GetTeamMemberList(teamId);
    }
}
