using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// 任务 / 工作日程分解服务
/// </summary>
public interface ITaskService
{
    /// <summary>新增 / 编辑任务，自动检测同一负责人的时间冲突并记录变更日志</summary>
    Task<ApiResult> SaveTaskAsync(TaskSaveDto dto, long operUserId);

    /// <summary>拖拽变更任务状态，记录变更日志并联动进度</summary>
    Task<ApiResult> UpdateStatusAsync(TaskStatusUpdateDto dto, long operUserId);

    /// <summary>看板任务列表（可按项目筛选，联表负责人与项目名）</summary>
    Task<ApiResult<List<TaskBoardDto>>> GetBoardAsync(long? projectId, long operUserId);
}
