using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>项目风险台账</summary>
[ApiController]
[Route("api/risk")]
[Authorize]
public class RiskController : ControllerBase
{
    private readonly IRiskService _service;

    public RiskController(IRiskService service)
    {
        _service = service;
    }

    [HttpPost("save")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Save([FromBody] RiskSaveDto dto)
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
    public async Task<ApiResult<PageResult<RiskDto>>> Page(
        [FromQuery] PageQuery query,
        [FromQuery] long? projectId,
        [FromQuery] int? status,
        [FromQuery] string? level)
    {
        return await _service.GetPageAsync(query, projectId, status, level);
    }
}
