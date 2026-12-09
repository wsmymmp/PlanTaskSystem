using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Enums;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 汇总大屏统计实现：聚合项目、任务、变更单指标
/// </summary>
public class StatService : IStatService
{
    private readonly AppDbContext _db;

    public StatService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<BoardSummaryDto> GetBoardSummaryAsync()
    {
        // 修复：原实现把 projects / tasks / changes 三张表整表 ToListAsync 后在内存里统计，
        // 数据量一大就拖库；这里改为数据库端聚合，只回传计数。
        var projectGroups = await _db.Projects
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var taskGroups = await _db.Tasks
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var changeGroups = await _db.ProjectChanges
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var conflictTask = await _db.Tasks.CountAsync(t => t.IsTimeConflict == 1);

        var recentProjects = await _db.Projects
            .OrderByDescending(p => p.UpdateTime)
            .Take(8)
            .Select(p => new ProjectBriefDto
            {
                Id = p.Id,
                ProjectName = p.ProjectName,
                Status = (int)p.Status,
                Progress = p.Progress
            })
            .ToListAsync();

        var summary = new BoardSummaryDto
        {
            ProjectCount = projectGroups.Sum(x => x.Count),
            RunningProject = projectGroups.Where(x => x.Status == ProjectStatusEnum.Running).Sum(x => x.Count),
            FinishedProject = projectGroups.Where(x => x.Status == ProjectStatusEnum.Finished).Sum(x => x.Count),
            ConflictTask = conflictTask,
            TaskGroups = new List<NameCountDto>
            {
                new() { Key = (int)TaskStatusEnum.WaitStart, Name = "待开始", Count = taskGroups.Where(x => x.Status == TaskStatusEnum.WaitStart).Sum(x => x.Count) },
                new() { Key = (int)TaskStatusEnum.Running, Name = "进行中", Count = taskGroups.Where(x => x.Status == TaskStatusEnum.Running).Sum(x => x.Count) },
                new() { Key = (int)TaskStatusEnum.Finished, Name = "已完成", Count = taskGroups.Where(x => x.Status == TaskStatusEnum.Finished).Sum(x => x.Count) },
                new() { Key = (int)TaskStatusEnum.Overdue, Name = "逾期", Count = taskGroups.Where(x => x.Status == TaskStatusEnum.Overdue).Sum(x => x.Count) }
            },
            ChangeGroups = new List<NameCountDto>
            {
                new() { Key = (int)ChangeStatusEnum.Pending, Name = "待审批", Count = changeGroups.Where(x => x.Status == (int)ChangeStatusEnum.Pending).Sum(x => x.Count) },
                new() { Key = (int)ChangeStatusEnum.Approved, Name = "已通过", Count = changeGroups.Where(x => x.Status == (int)ChangeStatusEnum.Approved).Sum(x => x.Count) },
                new() { Key = (int)ChangeStatusEnum.Rejected, Name = "已驳回", Count = changeGroups.Where(x => x.Status == (int)ChangeStatusEnum.Rejected).Sum(x => x.Count) },
                new() { Key = (int)ChangeStatusEnum.Canceled, Name = "已撤销", Count = changeGroups.Where(x => x.Status == (int)ChangeStatusEnum.Canceled).Sum(x => x.Count) }
            },
            RecentProjects = recentProjects
        };

        return summary;
    }
}
