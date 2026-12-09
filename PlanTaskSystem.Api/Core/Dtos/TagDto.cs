namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 标签项
/// </summary>
public class TagDto
{
    public long Id { get; set; }

    public string TagName { get; set; } = string.Empty;

    public string Color { get; set; } = "#409EFF";

    public string? TagType { get; set; }
}

/// <summary>
/// 标签新增 / 编辑入参
/// </summary>
public class TagSaveDto
{
    public long Id { get; set; }

    public string TagName { get; set; } = string.Empty;

    public string Color { get; set; } = "#409EFF";

    public string? TagType { get; set; }
}
