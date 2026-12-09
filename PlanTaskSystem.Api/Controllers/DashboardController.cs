using System.Security.Claims;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 工作台看板：统计、周日历、今日任务、调整记录
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _service;

    public DashboardController(IDashboardService service)
    {
        _service = service;
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirst("UserId")?.Value;
        return long.TryParse(claim, out var id) ? id : 0;
    }

    /// <summary>首页统计：今日待办 / 进行中 / 逾期 / 时间冲突</summary>
    [HttpGet("stat")]
    public async Task<ApiResult<DashboardStatDto>> GetStat()
    {
        var data = await _service.GetHomeStat(GetCurrentUserId());
        return ApiResult<DashboardStatDto>.Ok(data);
    }

    /// <summary>周日历日程块</summary>
    [HttpGet("weekSchedule")]
    public async Task<ApiResult<List<TaskCalendarDto>>> WeekSchedule([FromQuery] DateTime start, [FromQuery] DateTime end)
    {
        var data = await _service.GetWeekTask(start, end, GetCurrentUserId());
        return ApiResult<List<TaskCalendarDto>>.Ok(data);
    }

    /// <summary>今日任务清单</summary>
    [HttpGet("today")]
    public async Task<ApiResult<List<TaskEntity>>> TodayTask()
    {
        var data = await _service.GetTodayTask(GetCurrentUserId());
        return ApiResult<List<TaskEntity>>.Ok(data);
    }

    /// <summary>最近调整记录（分页）</summary>
    [HttpGet("log")]
    public async Task<ApiResult<PageResult<TaskChangeLog>>> Log([FromQuery] PageQuery query)
    {
        var data = await _service.GetChangeLog(query);
        return ApiResult<PageResult<TaskChangeLog>>.Ok(data);
    }
}

