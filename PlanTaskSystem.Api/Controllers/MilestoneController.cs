using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>项目里程碑</summary>
[ApiController]
[Route("api/milestone")]
[Authorize]
public class MilestoneController : ControllerBase
{
    private readonly IMilestoneService _service;

    public MilestoneController(IMilestoneService service)
    {
        _service = service;
    }

    [HttpPost("save")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Save([FromBody] MilestoneSaveDto dto)
    {
        return await _service.SaveAsync(dto);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteAsync(id);
    }

    [HttpGet("page")]
    public async Task<ApiResult<PageResult<MilestoneDto>>> Page(
        [FromQuery] PageQuery query,
        [FromQuery] long? projectId,
        [FromQuery] int? status)
    {
        return await _service.GetPageAsync(query, projectId, status);
    }
}
