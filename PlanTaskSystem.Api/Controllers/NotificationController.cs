using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>站内通知</summary>
[ApiController]
[Route("api/notification")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationController(INotificationService service)
    {
        _service = service;
    }

    [HttpGet("list")]
    public async Task<ApiResult<List<NotificationDto>>> List([FromQuery] bool unreadOnly = false)
    {
        return await _service.GetListAsync(User.GetUserId(), unreadOnly);
    }

    [HttpGet("unreadCount")]
    public async Task<ApiResult<int>> UnreadCount()
    {
        return await _service.UnreadCountAsync(User.GetUserId());
    }

    [HttpPost("read/{id}")]
    public async Task<ApiResult> Read(long id)
    {
        return await _service.MarkReadAsync(id, User.GetUserId());
    }

    [HttpPost("readAll")]
    public async Task<ApiResult> ReadAll()
    {
        return await _service.MarkAllReadAsync(User.GetUserId());
    }
}
