using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 项目管理服务
/// </summary>
public interface IProjectService
{
    Task<ApiResult> SaveProjectAsync(ProjectSaveDto dto);

    Task<ApiResult> DeleteProjectAsync(long id);

    Task<ApiResult<PageResult<ProjectDto>>> GetProjectPageAsync(PageQuery dto, int? status);
}
