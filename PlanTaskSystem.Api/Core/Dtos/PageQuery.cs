namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 分页查询入参（页码与页大小在赋值处即做钳制，避免 Skip 负数或一次拉全表）
/// </summary>
public class PageQuery
{
    private int _pageIndex = 1;
    private int _pageSize = 10;

    /// <summary>页码，从 1 开始</summary>
    public int PageIndex
    {
        get => _pageIndex;
        set => _pageIndex = value < 1 ? 1 : value;
    }

    /// <summary>页大小，1~100</summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? 10 : (value > 100 ? 100 : value);
    }

    /// <summary>模糊查询关键字（各模块自行决定匹配字段）</summary>
    public string? Keyword { get; set; }

    public int Skip => (PageIndex - 1) * PageSize;
}
