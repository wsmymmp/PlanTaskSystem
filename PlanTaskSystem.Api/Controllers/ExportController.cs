using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>Excel 报表导出</summary>
[ApiController]
[Route("api/export")]
[Authorize(Roles = "admin,manager")]
public class ExportController : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IExportService _service;

    public ExportController(IExportService service)
    {
        _service = service;
    }

    [HttpGet("tasks")]
    public IActionResult Tasks([FromQuery] long? projectId)
    {
        return Excel(_service.BuildTasksXlsx(projectId), "tasks");
    }

    [HttpGet("worklogs")]
    public IActionResult Worklogs([FromQuery] long? projectId)
    {
        return Excel(_service.BuildWorklogsXlsx(projectId), "worklogs");
    }

    [HttpGet("risks")]
    public IActionResult Risks([FromQuery] long? projectId)
    {
        return Excel(_service.BuildRisksXlsx(projectId), "risks");
    }

    [HttpGet("projects")]
    public IActionResult Projects()
    {
        return Excel(_service.BuildProjectSummaryXlsx(), "projects");
    }

    private FileContentResult Excel(byte[] bytes, string prefix)
    {
        var name = $"{prefix}-{DateTime.Now:yyyyMMddHHmm}.xlsx";
        return File(bytes, ExcelContentType, name);
    }
}
