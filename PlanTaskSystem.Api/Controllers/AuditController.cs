using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>操作审计日志</summary>
[ApiController]
[Route("api/audit")]
[Authorize(Roles = "admin")]
public class AuditController : ControllerBase
{
    private readonly IAuditService _service;

    public AuditController(IAuditService service)
    {
        _service = service;
    }

    [HttpGet("page")]
    public async Task<ApiResult<PageResult<AuditLogDto>>> Page(
        [FromQuery] PageQuery query,
        [FromQuery] string? module,
        [FromQuery] long? operatorId,
        [FromQuery] DateTime? start,
        [FromQuery] DateTime? end)
    {
        return await _service.GetPageAsync(query, module, operatorId, start, end);
    }
}
