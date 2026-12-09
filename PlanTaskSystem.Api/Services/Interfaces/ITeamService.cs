using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 团队管理服务
/// </summary>
public interface ITeamService
{
    Task<ApiResult> SaveTeamAsync(TeamSaveDto dto, long operUserId);

    Task<ApiResult> DeleteTeamAsync(long id);

    Task<ApiResult<PageResult<TeamDto>>> GetTeamPageAsync(PageQuery dto);

    Task<ApiResult> AddTeamMemberAsync(long teamId, long userId, int role);

    Task<ApiResult> RemoveTeamMemberAsync(long teamId, long userId);

    Task<ApiResult<List<TeamMemberDto>>> GetTeamMemberList(long teamId);
}
