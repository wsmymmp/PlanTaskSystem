using Microsoft.AspNetCore.Http;
using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>文档库与版本管理</summary>
public interface IDocumentService
{
    Task<ApiResult<DocumentDto>> UploadAsync(long projectId, string docName, string? remark, IFormFile file, long operUserId);

    Task<ApiResult<PageResult<DocumentDto>>> GetPageAsync(PageQuery query, long? projectId, bool currentOnly);

    Task<ApiResult> DeleteAsync(long id, long operUserId);

    /// <summary>取物理文件绝对路径（同时校验是否位于上传目录内）</summary>
    string? ResolveFilePath(long id, out string fileName);
}
