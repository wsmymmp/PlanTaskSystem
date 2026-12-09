using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>工时填报与审批</summary>
[ApiController]
[Route("api/worklog")]
[Authorize]
public class WorklogController : ControllerBase
{
    private readonly IWorklogService _service;

    public WorklogController(IWorklogService service)
    {
        _service = service;
    }

    /// <summary>填报 / 修改工时</summary>
    [HttpPost("save")]
    public async Task<ApiResult> Save([FromBody] WorklogSaveDto dto)
    {
        return await _service.SaveAsync(dto, User.GetUserId());
    }

    /// <summary>删除自己的待审批工时</summary>
    [HttpDelete("{id}")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteAsync(id, User.GetUserId());
    }

    /// <summary>工时审批（项目经理 / 管理员）</summary>
    [HttpPost("audit")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Audit([FromBody] WorklogAuditDto dto)
    {
        return await _service.AuditAsync(dto, User.GetUserId());
    }

    /// <summary>工时列表</summary>
    [HttpGet("page")]
    public async Task<ApiResult<PageResult<WorklogDto>>> Page(
        [FromQuery] PageQuery query,
        [FromQuery] long? projectId,
        [FromQuery] long? userId,
        [FromQuery] int? status,
        [FromQuery] DateTime? start,
        [FromQuery] DateTime? end)
    {
        return await _service.GetPageAsync(query, projectId, userId, status, start, end);
    }

    /// <summary>工时统计（按人 / 按项目）</summary>
    [HttpGet("stat")]
    public async Task<ApiResult<WorklogStatDto>> Stat([FromQuery] long? projectId, [FromQuery] DateTime? start, [FromQuery] DateTime? end)
    {
        return await _service.GetStatAsync(projectId, start, end);
    }
}
