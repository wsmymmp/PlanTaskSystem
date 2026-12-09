using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 标签管理服务
/// </summary>
public interface ITagService
{
    Task<ApiResult> SaveTagAsync(TagSaveDto dto);

    Task<ApiResult> DeleteTagAsync(long id);

    Task<ApiResult<List<TagDto>>> GetTagListAsync();
}
