namespace PlanTaskSystem.Api.Core.Enums;

/// <summary>
/// 项目状态
/// </summary>
public enum ProjectStatusEnum
{
    /// <summary>未开始</summary>
    NotStart = 0,

    /// <summary>进行中</summary>
    Running = 1,

    /// <summary>已完成</summary>
    Finished = 2,

    /// <summary>暂停</summary>
    Pause = 3
}
