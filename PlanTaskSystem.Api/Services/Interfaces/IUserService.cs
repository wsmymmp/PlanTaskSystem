using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 人员管理与登录服务
/// </summary>
public interface IUserService
{
    Task<ApiResult<TokenResultDto>> LoginAsync(LoginDto dto);

    /// <summary>当前登录用户信息（供前端刷新角色 / 姓名）</summary>
    Task<ApiResult<ProfileDto>> GetProfileAsync(long userId);

    Task<ApiResult> SaveUserAsync(UserSaveDto dto, long operUserId);

    Task<ApiResult> DeleteUserAsync(long id, long operUserId);

    Task<ApiResult<PageResult<UserDto>>> GetUserPageAsync(PageQuery dto, string? roleCode);
}
