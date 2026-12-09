namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 日历视图任务块。除展示字段外还带回 userId / projectId / priority / progress，
/// 便于前端在日历上直接编辑任务时回填完整信息（否则保存后负责人、项目会被清空）。
/// </summary>
public class TaskCalendarDto
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime Start { get; set; }

    public DateTime End { get; set; }

    public long UserId { get; set; }

    public string UserName { get; set; } = "";

    public long? ProjectId { get; set; }

    public int Priority { get; set; }

    public int Progress { get; set; }

    public int Status { get; set; }

    public int IsConflict { get; set; }
}
