using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 标签管理（增删改仅管理员）
/// </summary>
[ApiController]
[Route("api/tag")]
[Authorize]
public class TagController : ControllerBase
{
    private readonly ITagService _service;

    public TagController(ITagService service)
    {
        _service = service;
    }

    /// <summary>新增 / 编辑标签</summary>
    [HttpPost("save")]
    [Authorize(Roles = "admin")]
    public async Task<ApiResult> Save([FromBody] TagSaveDto dto)
    {
        return await _service.SaveTagAsync(dto);
    }

    /// <summary>删除标签</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteTagAsync(id);
    }

    /// <summary>标签全量列表</summary>
    [HttpGet("list")]
    public async Task<ApiResult<List<TagDto>>> List()
    {
        return await _service.GetTagListAsync();
    }
}
