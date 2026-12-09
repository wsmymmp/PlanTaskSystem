namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 文档版本列表项
/// </summary>
public class DocumentDto
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string DocName { get; set; } = string.Empty;

    public int Version { get; set; }

    public string FileName { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public string? Remark { get; set; }

    public long UploadUserId { get; set; }

    public string UploadUserName { get; set; } = string.Empty;

    public int IsCurrent { get; set; }

    public DateTime CreateTime { get; set; }
}
