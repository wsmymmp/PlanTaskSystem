using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 甘特图实现：任务条 + 前置依赖 + 关键路径（按工期最长链计算）
/// </summary>
public class GanttService : IGanttService
{
    private readonly AppDbContext _db;

    public GanttService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult<GanttResultDto>> GetGanttAsync(long? projectId, long userId)
    {
        var query = _db.Tasks.Where(t => t.StartTime != null && t.EndTime != null);

        // 指定项目看项目全量；未指定时只看自己的任务
        query = projectId.HasValue
            ? query.Where(t => t.ProjectId == projectId.Value)
            : query.Where(t => t.UserId == userId);

        var raw = await query
            .OrderBy(t => t.StartTime)
            .ThenBy(t => t.Id)
            .Select(t => new
            {
                t.Id,
                t.TaskTitle,
                t.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == t.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                t.UserId,
                UserName = _db.SysUsers.Where(u => u.Id == t.UserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                StartTime = t.StartTime!.Value,
                EndTime = t.EndTime!.Value,
                t.Progress,
                Status = (int)t.Status,
                t.Priority,
                t.MilestoneId,
                MilestoneName = _db.Milestones.Where(m => m.Id == t.MilestoneId).Select(m => m.Name).FirstOrDefault() ?? "",
                t.PredecessorIds,
                t.EstimateHours,
                t.SortOrder
            })
            .ToListAsync();

        var tasks = raw.Select(x =>
        {
            var duration = Math.Max((x.EndTime - x.StartTime).TotalDays, 0.5);
            return new GanttTaskDto
            {
                Id = x.Id,
                TaskTitle = x.TaskTitle,
                ProjectId = x.ProjectId,
                ProjectName = x.ProjectName,
                UserId = x.UserId,
                UserName = x.UserName,
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                Progress = x.Progress,
                Status = x.Status,
                Priority = x.Priority,
                MilestoneId = x.MilestoneId,
                MilestoneName = x.MilestoneName,
                EstimateHours = x.EstimateHours,
                DurationDays = Math.Round(duration, 2),
                PredecessorIds = ParseIds(x.PredecessorIds)
            };
        }).ToList();

        var criticalIds = ComputeCriticalPath(tasks);

        foreach (var task in tasks)
            task.IsCritical = criticalIds.Contains(task.Id);

        var result = new GanttResultDto
        {
            Tasks = tasks,
            CriticalPathIds = tasks.Where(t => t.IsCritical).Select(t => t.Id).ToList()
        };

        if (tasks.Count > 0)
        {
            result.RangeStart = tasks.Min(t => t.StartTime).Date;
            result.RangeEnd = tasks.Max(t => t.EndTime).Date.AddDays(1);
        }

        return ApiResult<GanttResultDto>.Ok(result);
    }

    /// <summary>
    /// 关键路径：按前置关系构建 DAG，取「工期之和最长」的链。
    /// 存在环时，环上的任务不参与传递（避免死循环）。
    /// </summary>
    private static HashSet<long> ComputeCriticalPath(List<GanttTaskDto> tasks)
    {
        var map = tasks.ToDictionary(t => t.Id);
        var inDegree = tasks.ToDictionary(t => t.Id, _ => 0);
        var successors = tasks.ToDictionary(t => t.Id, _ => new List<long>());

        foreach (var task in tasks)
        {
            foreach (var predId in task.PredecessorIds)
            {
                if (!map.ContainsKey(predId)) continue;
                successors[predId].Add(task.Id);
                inDegree[task.Id]++;
            }
        }

        // Kahn 拓扑排序
        var queue = new Queue<long>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        var order = new List<long>();
        var degrees = inDegree.ToDictionary(kv => kv.Key, kv => kv.Value);

        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            order.Add(id);
            foreach (var next in successors[id])
            {
                degrees[next]--;
                if (degrees[next] == 0) queue.Enqueue(next);
            }
        }

        // 环上剩余任务追加到末尾（仅按自身工期参与）
        foreach (var task in tasks)
            if (!order.Contains(task.Id)) order.Add(task.Id);

        var finish = new Dictionary<long, double>();
        var criticalPred = new Dictionary<long, long>();

        foreach (var id in order)
        {
            var task = map[id];
            var preds = task.PredecessorIds.Where(map.ContainsKey).ToList();
            double best = 0;
            long bestPred = 0;

            foreach (var predId in preds)
            {
                var predFinish = finish.GetValueOrDefault(predId, 0);
                if (predFinish > best)
                {
                    best = predFinish;
                    bestPred = predId;
                }
            }

            finish[id] = best + Math.Max(task.DurationDays, 0.5);
            if (bestPred > 0) criticalPred[id] = bestPred;
        }

        if (finish.Count == 0) return new HashSet<long>();

        var end = finish.OrderByDescending(kv => kv.Value).First().Key;
        var path = new HashSet<long>();
        var cursor = end;
        while (cursor > 0 && path.Add(cursor))
        {
            if (!criticalPred.TryGetValue(cursor, out var prev)) break;
            cursor = prev;
        }

        return path;
    }

    private static List<long> ParseIds(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<long>();
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => long.TryParse(s.Trim(), out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();
    }
}
