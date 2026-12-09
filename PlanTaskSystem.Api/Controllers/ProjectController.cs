using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 项目管理（保存/删除需项目经理及以上）
/// </summary>
[ApiController]
[Route("api/project")]
[Authorize]
public class ProjectController : ControllerBase
{
    private readonly IProjectService _service;

    public ProjectController(IProjectService service)
    {
        _service = service;
    }

    /// <summary>新增 / 编辑项目</summary>
    [HttpPost("save")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Save([FromBody] ProjectSaveDto dto)
    {
        return await _service.SaveProjectAsync(dto);
    }

    /// <summary>删除项目</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteProjectAsync(id);
    }

    /// <summary>项目分页列表（支持关键字与状态筛选）</summary>
    [HttpGet("page")]
    public async Task<ApiResult<PageResult<ProjectDto>>> Page([FromQuery] PageQuery dto, [FromQuery] int? status)
    {
        return await _service.GetProjectPageAsync(dto, status);
    }
}
