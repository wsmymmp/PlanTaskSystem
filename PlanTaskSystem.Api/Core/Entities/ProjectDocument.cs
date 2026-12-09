namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 文档库：同一文档多版本管理，IsCurrent 标记当前生效版本
/// </summary>
public class ProjectDocument
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    /// <summary>文档名称（逻辑名，同一名称的不同版本共用）</summary>
    public string DocName { get; set; } = string.Empty;

    /// <summary>版本号，从 1 递增</summary>
    public int Version { get; set; }

    /// <summary>上传时的原始文件名</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>服务器相对路径（保存在 App_Data/uploads 下）</summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>文件大小（字节）</summary>
    public long FileSize { get; set; }

    /// <summary>版本说明</summary>
    public string? Remark { get; set; }

    public long UploadUserId { get; set; }

    /// <summary>是否当前版本</summary>
    public int IsCurrent { get; set; } = 1;

    public DateTime CreateTime { get; set; } = DateTime.Now;
}
