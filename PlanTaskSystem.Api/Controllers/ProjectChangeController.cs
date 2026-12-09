using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>
/// 项目变更管理（审批需项目经理及以上）
/// </summary>
[ApiController]
[Route("api/projectChange")]
[Authorize]
public class ProjectChangeController : ControllerBase
{
    private readonly IProjectChangeService _service;

    public ProjectChangeController(IProjectChangeService service)
    {
        _service = service;
    }

    /// <summary>新增 / 编辑变更单</summary>
    [HttpPost("save")]
    public async Task<ApiResult> Save([FromBody] ChangeSaveDto dto)
    {
        return await _service.SaveChangeAsync(dto, User.GetUserId(), User.GetRealName());
    }

    /// <summary>删除变更单</summary>
    [HttpDelete("{id}")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteChangeAsync(id);
    }

    /// <summary>变更单分页列表（支持项目与状态筛选）</summary>
    [HttpGet("page")]
    public async Task<ApiResult<PageResult<ChangeDto>>> Page([FromQuery] PageQuery dto,
        [FromQuery] long? projectId, [FromQuery] int? status)
    {
        return await _service.GetChangePageAsync(dto, projectId, status);
    }

    /// <summary>审批：通过 / 驳回</summary>
    [HttpPost("audit")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Audit([FromBody] ChangeAuditDto dto)
    {
        return await _service.AuditChangeAsync(dto, User.GetUserId());
    }

    /// <summary>申请人撤销变更单</summary>
    [HttpPost("cancel/{id}")]
    public async Task<ApiResult> Cancel(long id)
    {
        return await _service.CancelChangeAsync(id, User.GetUserId());
    }
}
