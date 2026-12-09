using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Controllers;

/// <summary>文档库（多版本）</summary>
[ApiController]
[Route("api/document")]
[Authorize]
public class DocumentController : ControllerBase
{
    private readonly IDocumentService _service;

    public DocumentController(IDocumentService service)
    {
        _service = service;
    }

    /// <summary>上传新版本（同名文档版本自动 +1）</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<ApiResult<DocumentDto>> Upload(
        [FromForm] long projectId,
        [FromForm] string? docName,
        [FromForm] string? remark,
        [FromForm] IFormFile? file)
    {
        if (file == null) return ApiResult<DocumentDto>.Fail("请选择文件");
        return await _service.UploadAsync(projectId, docName ?? "", remark, file, User.GetUserId());
    }

    /// <summary>文档版本列表</summary>
    [HttpGet("page")]
    public async Task<ApiResult<PageResult<DocumentDto>>> Page(
        [FromQuery] PageQuery query,
        [FromQuery] long? projectId,
        [FromQuery] bool currentOnly = false)
    {
        return await _service.GetPageAsync(query, projectId, currentOnly);
    }

    /// <summary>下载文档</summary>
    [HttpGet("download/{id}")]
    public IActionResult Download(long id)
    {
        var path = _service.ResolveFilePath(id, out var fileName);
        if (path == null) return NotFound(ApiResult.Fail("文件不存在或已被删除"));
        return PhysicalFile(path, "application/octet-stream", fileName);
    }

    [HttpDelete("{id}")]
    public async Task<ApiResult> Delete(long id)
    {
        return await _service.DeleteAsync(id, User.GetUserId());
    }
}
