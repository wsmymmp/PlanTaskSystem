using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>项目预算</summary>
[ApiController]
[Route("api/budget")]
[Authorize]
public class BudgetController : ControllerBase
{
    private readonly IBudgetService _service;

    public BudgetController(IBudgetService service)
    {
        _service = service;
    }

    [HttpPost("save")]
    [Authorize(Roles = "admin,manager")]
    public async Task<ApiResult> Save([FromBody] BudgetSaveDto dto)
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
    public async Task<ApiResult<PageResult<BudgetDto>>> Page([FromQuery] PageQuery query, [FromQuery] long? projectId)
    {
        return await _service.GetPageAsync(query, projectId);
    }

    /// <summary>项目预算汇总（预算 / 实际 / 人工成本 / 使用率）</summary>
    [HttpGet("summary")]
    public async Task<ApiResult<BudgetSummaryDto>> Summary([FromQuery] long projectId)
    {
        return await _service.GetSummaryAsync(projectId);
    }
}
