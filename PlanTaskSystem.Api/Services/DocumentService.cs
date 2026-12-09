using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 文档库：同一文档按版本递增，旧版本自动降级为非当前
/// </summary>
public class DocumentService : IDocumentService
{
    private static readonly string[] AllowedExtensions =
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".txt", ".md", ".png", ".jpg", ".jpeg", ".zip", ".rar", ".7z", ".csv"
    };

    private const long MaxSize = 50 * 1024 * 1024;

    private readonly AppDbContext _db;

    public DocumentService(AppDbContext db)
    {
        _db = db;
    }

    private static string UploadRoot => Path.Combine(AppContext.BaseDirectory, "App_Data", "uploads");

    public async Task<ApiResult<DocumentDto>> UploadAsync(long projectId, string docName, string? remark, IFormFile file, long operUserId)
    {
        if (file == null || file.Length == 0) return ApiResult<DocumentDto>.Fail("请选择要上传的文件");
        if (file.Length > MaxSize) return ApiResult<DocumentDto>.Fail("文件不能超过 50MB");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return ApiResult<DocumentDto>.Fail($"不支持的文件类型：{ext}");

        if (!await _db.Projects.AnyAsync(p => p.Id == projectId))
            return ApiResult<DocumentDto>.Fail("所属项目不存在");

        var name = string.IsNullOrWhiteSpace(docName) ? Path.GetFileNameWithoutExtension(file.FileName) : docName.Trim();
        if (name.Length > 100) return ApiResult<DocumentDto>.Fail("文档名称不能超过 100 字");

        // 版本号：同项目同名的最大版本 + 1
        var maxVersion = await _db.ProjectDocuments
            .Where(d => d.ProjectId == projectId && d.DocName == name)
            .MaxAsync(d => (int?)d.Version) ?? 0;
        var version = maxVersion + 1;

        // 旧版本降级
        await _db.ProjectDocuments
            .Where(d => d.ProjectId == projectId && d.DocName == name && d.IsCurrent == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.IsCurrent, 0));

        var projectDir = Path.Combine(UploadRoot, projectId.ToString());
        Directory.CreateDirectory(projectDir);

        // 文件名用 GUID，杜绝路径穿越与同名覆盖
        var storedName = $"{Guid.NewGuid():N}{ext}";
        var physicalPath = Path.Combine(projectDir, storedName);

        using (var stream = new FileStream(physicalPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream);
        }

        var entity = new ProjectDocument
        {
            ProjectId = projectId,
            DocName = name,
            Version = version,
            FileName = Path.GetFileName(file.FileName),
            FilePath = Path.Combine(projectId.ToString(), storedName),
            FileSize = file.Length,
            Remark = remark,
            UploadUserId = operUserId,
            IsCurrent = 1,
            CreateTime = DateTime.Now
        };

        _db.ProjectDocuments.Add(entity);
        await _db.SaveChangesAsync();

        var dto = new DocumentDto
        {
            Id = entity.Id,
            ProjectId = entity.ProjectId,
            DocName = entity.DocName,
            Version = entity.Version,
            FileName = entity.FileName,
            FileSize = entity.FileSize,
            Remark = entity.Remark,
            UploadUserId = entity.UploadUserId,
            UploadUserName = await _db.SysUsers.Where(u => u.Id == operUserId).Select(u => u.RealName).FirstOrDefaultAsync() ?? "",
            IsCurrent = entity.IsCurrent,
            CreateTime = entity.CreateTime
        };

        return ApiResult<DocumentDto>.Ok(dto, $"上传成功（第 {version} 版）");
    }

    public async Task<ApiResult<PageResult<DocumentDto>>> GetPageAsync(PageQuery query, long? projectId, bool currentOnly)
    {
        var q = _db.ProjectDocuments.AsQueryable();
        if (projectId.HasValue) q = q.Where(d => d.ProjectId == projectId.Value);
        if (currentOnly) q = q.Where(d => d.IsCurrent == 1);

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var kw = query.Keyword.Trim();
            q = q.Where(d => d.DocName.Contains(kw) || d.FileName.Contains(kw));
        }

        var total = await q.CountAsync();

        var raw = await q
            .OrderByDescending(d => d.CreateTime)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(d => new
            {
                d.Id,
                d.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == d.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                d.DocName,
                d.Version,
                d.FileName,
                d.FileSize,
                d.Remark,
                d.UploadUserId,
                UploadUserName = _db.SysUsers.Where(u => u.Id == d.UploadUserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                d.IsCurrent,
                d.CreateTime
            })
            .ToListAsync();

        var list = raw.Select(x => new DocumentDto
        {
            Id = x.Id,
            ProjectId = x.ProjectId,
            ProjectName = x.ProjectName,
            DocName = x.DocName,
            Version = x.Version,
            FileName = x.FileName,
            FileSize = x.FileSize,
            Remark = x.Remark,
            UploadUserId = x.UploadUserId,
            UploadUserName = x.UploadUserName,
            IsCurrent = x.IsCurrent,
            CreateTime = x.CreateTime
        }).ToList();

        return ApiResult<PageResult<DocumentDto>>.Ok(new PageResult<DocumentDto> { Total = total, List = list });
    }

    public async Task<ApiResult> DeleteAsync(long id, long operUserId)
    {
        var doc = await _db.ProjectDocuments.FindAsync(id);
        if (doc == null) return ApiResult.Fail("文档不存在");

        _db.ProjectDocuments.Remove(doc);
        await _db.SaveChangesAsync();

        // 若删除的是当前版本，把最新历史版本恢复为当前
        if (doc.IsCurrent == 1)
        {
            var latest = await _db.ProjectDocuments
                .Where(d => d.ProjectId == doc.ProjectId && d.DocName == doc.DocName)
                .OrderByDescending(d => d.Version)
                .FirstOrDefaultAsync();

            if (latest != null)
            {
                latest.IsCurrent = 1;
                await _db.SaveChangesAsync();
            }
        }

        // 物理文件删除（限定在上传目录内）
        var path = Path.Combine(UploadRoot, doc.FilePath);
        if (IsInsideRoot(path) && File.Exists(path))
        {
            try { File.Delete(path); } catch { /* 文件被占用时忽略，不影响业务数据 */ }
        }

        return ApiResult.Ok("删除成功");
    }

    public string? ResolveFilePath(long id, out string fileName)
    {
        fileName = "";
        var doc = _db.ProjectDocuments.FirstOrDefault(d => d.Id == id);
        if (doc == null) return null;

        var path = Path.Combine(UploadRoot, doc.FilePath);
        if (!IsInsideRoot(path) || !File.Exists(path)) return null;

        fileName = doc.FileName;
        return path;
    }

    private static bool IsInsideRoot(string path)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetFullPath(UploadRoot);
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }
}
