using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 任务 / 工作日程分解
/// </summary>
[ApiController]
[Route("api/task")]
[Authorize]
public class TaskController : ControllerBase
{
    private readonly ITaskService _service;

    public TaskController(ITaskService service)
    {
        _service = service;
    }

    /// <summary>新增 / 编辑任务（自动检测时间冲突并记录变更日志）</summary>
    [HttpPost("save")]
    public async Task<ApiResult> Save([FromBody] TaskSaveDto dto)
    {
        return await _service.SaveTaskAsync(dto, User.GetUserId());
    }

    /// <summary>拖拽变更任务状态</summary>
    [HttpPost("updateStatus")]
    public async Task<ApiResult> UpdateStatus([FromBody] TaskStatusUpdateDto dto)
    {
        return await _service.UpdateStatusAsync(dto, User.GetUserId());
    }

    /// <summary>看板任务列表（传 projectId 看项目全部任务，不传看我的任务）</summary>
    [HttpGet("board")]
    public async Task<ApiResult<List<TaskBoardDto>>> Board([FromQuery] long? projectId)
    {
        return await _service.GetBoardAsync(projectId, User.GetUserId());
    }
}
