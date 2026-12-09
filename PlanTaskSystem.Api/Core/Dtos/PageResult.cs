namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 分页返回结构
/// </summary>
public class PageResult<T>
{
    public long Total { get; set; }

    public List<T> List { get; set; } = new();
}
