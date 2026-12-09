using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>甘特图</summary>
[ApiController]
[Route("api/gantt")]
[Authorize]
public class GanttController : ControllerBase
{
    private readonly IGanttService _service;

    public GanttController(IGanttService service)
    {
        _service = service;
    }

    /// <summary>甘特图数据：任务条 + 依赖 + 关键路径</summary>
    [HttpGet]
    public async Task<ApiResult<GanttResultDto>> Get([FromQuery] long? projectId)
    {
        return await _service.GetGanttAsync(projectId, User.GetUserId());
    }
}
