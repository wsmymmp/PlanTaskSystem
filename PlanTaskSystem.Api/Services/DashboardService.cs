using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Core.Enums;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 工作台看板实现：统计、周日历、今日任务、调整记录
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly AppDbContext _db;
    private readonly IRedisService _redis;

    public DashboardService(AppDbContext db, IRedisService redis)
    {
        _db = db;
        _redis = redis;
    }

    public async Task<DashboardStatDto> GetHomeStat(long userId)
    {
        var cacheKey = $"dashboard:user:{userId}";
        var cached = await _redis.GetAsync<DashboardStatDto>(cacheKey);
        if (cached != null) return cached;

        var today = DateTime.Now.Date;
        var tomorrow = today.AddDays(1);

        // 一次聚合查询完成 4 个指标（原实现发给数据库 4 条独立 COUNT）
        var stat = await _db.Tasks
            .Where(x => x.UserId == userId)
            .GroupBy(x => 1)
            .Select(g => new DashboardStatDto
            {
                TodayTodo = g.Count(x => x.StartTime != null && x.StartTime >= today && x.StartTime < tomorrow),
                RunningTask = g.Count(x => x.Status == TaskStatusEnum.Running),
                OverdueTask = g.Count(x => x.Status == TaskStatusEnum.Overdue),
                ConflictTask = g.Count(x => x.IsTimeConflict == 1)
            })
            .FirstOrDefaultAsync() ?? new DashboardStatDto();

        await _redis.SetAsync(cacheKey, stat, TimeSpan.FromMinutes(10));
        return stat;
    }

    public async Task<List<TaskCalendarDto>> GetWeekTask(DateTime start, DateTime end, long userId)
    {
        // 重叠判定：只要与查询区间有交集就返回（原实现要求任务完全落在区间内，跨周任务会丢失）
        return await _db.Tasks
            .Where(t => t.UserId == userId
                        && t.StartTime != null && t.EndTime != null
                        && t.StartTime < end
                        && t.EndTime > start)
            .Select(t => new TaskCalendarDto
            {
                Id = t.Id,
                Title = t.TaskTitle,
                Start = t.StartTime!.Value,
                End = t.EndTime!.Value,
                UserId = t.UserId,
                UserName = _db.SysUsers.Where(u => u.Id == t.UserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                ProjectId = t.ProjectId,
                Priority = t.Priority,
                Progress = t.Progress,
                Status = (int)t.Status,
                IsConflict = t.IsTimeConflict
            })
            .OrderBy(t => t.Start)
            .ToListAsync();
    }

    public async Task<List<TaskEntity>> GetTodayTask(long userId)
    {
        var today = DateTime.Now.Date;
        var tomorrow = today.AddDays(1);
        return await _db.Tasks
            .Where(x => x.UserId == userId
                        && x.StartTime != null
                        && x.StartTime >= today && x.StartTime < tomorrow)
            .OrderBy(x => x.StartTime)
            .ToListAsync();
    }

    public async Task<PageResult<TaskChangeLog>> GetChangeLog(PageQuery dto)
    {
        var total = await _db.TaskChangeLogs.CountAsync();

        var list = await _db.TaskChangeLogs
            .OrderByDescending(x => x.OperateTime)
            .Skip(dto.Skip)
            .Take(dto.PageSize)
            .ToListAsync();

        return new PageResult<TaskChangeLog> { Total = total, List = list };
    }
}
