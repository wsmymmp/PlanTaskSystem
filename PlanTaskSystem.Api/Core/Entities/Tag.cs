namespace PlanTaskSystem.Api.Core.Entities;

/// <summary>
/// 标签表
/// </summary>
public class Tag
{
    public long Id { get; set; }

    public string TagName { get; set; } = string.Empty;

    public string Color { get; set; } = "#409EFF";

    public string? TagType { get; set; }

    public DateTime CreateTime { get; set; } = DateTime.Now;
}
