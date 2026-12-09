using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>批次管理</summary>
[ApiController]
[Route("api/batch")]
[Authorize]
public class BatchController : ControllerBase
{
    private readonly IBatchService _service;

    public BatchController(IBatchService service)
    {
        _service = service;
    }

    [HttpPost("save")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Save([FromBody] BatchSaveDto dto)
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
    public async Task<ApiResult<PageResult<BatchDto>>> Page(
        [FromQuery] PageQuery query,
        [FromQuery] long? projectId,
        [FromQuery] int? status)
    {
        return await _service.GetPageAsync(query, projectId, status);
    }
}
