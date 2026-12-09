using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 汇总大屏统计
/// </summary>
[ApiController]
[Route("api/stat")]
[Authorize]
public class StatController : ControllerBase
{
    private readonly IStatService _service;

    public StatController(IStatService service)
    {
        _service = service;
    }

    /// <summary>汇总大屏看板数据</summary>
    [HttpGet("board")]
    public async Task<ApiResult<BoardSummaryDto>> Board()
    {
        var data = await _service.GetBoardSummaryAsync();
        return ApiResult<BoardSummaryDto>.Ok(data);
    }
}

