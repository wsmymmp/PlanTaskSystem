using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// Excel 报表导出：任务 / 工时 / 风险 / 项目汇总
/// </summary>
public class ExportService : IExportService
{
    private readonly AppDbContext _db;

    public ExportService(AppDbContext db)
    {
        _db = db;
    }

    public byte[] BuildTasksXlsx(long? projectId)
    {
        var tasks = _db.Tasks.AsQueryable();
        if (projectId.HasValue) tasks = tasks.Where(t => t.ProjectId == projectId.Value);

        var rows = tasks
            .OrderBy(t => t.StartTime)
            .Select(t => new
            {
                t.TaskTitle,
                ProjectName = _db.Projects.Where(p => p.Id == t.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "—",
                UserName = _db.SysUsers.Where(u => u.Id == t.UserId).Select(u => u.RealName).FirstOrDefault() ?? "—",
                t.StartTime,
                t.EndTime,
                t.Status,
                t.Priority,
                t.Progress,
                t.EstimateHours
            })
            .ToList()
            .Select(t => (IReadOnlyList<object?>)new object?[]
            {
                t.TaskTitle,
                t.ProjectName,
                t.UserName,
                t.StartTime?.ToString("yyyy-MM-dd HH:mm") ?? "",
                t.EndTime?.ToString("yyyy-MM-dd HH:mm") ?? "",
                StatusName(t.Status),
                PriorityName(t.Priority),
                t.Progress,
                t.EstimateHours
            })
            .ToList();

        return SimpleXlsx.Build("任务报表",
            new[] { "任务标题", "所属项目", "负责人", "开始时间", "结束时间", "状态", "优先级", "进度(%)", "预估工时" }, rows);
    }

    public byte[] BuildWorklogsXlsx(long? projectId)
    {
        var logs = _db.Worklogs.AsQueryable();
        if (projectId.HasValue) logs = logs.Where(w => w.ProjectId == projectId.Value);

        var rates = _db.SysUsers.Select(u => new { u.Id, u.HourlyRate }).ToList()
            .ToDictionary(x => x.Id, x => x.HourlyRate);

        var rows = logs
            .OrderByDescending(w => w.WorkDate)
            .Select(w => new
            {
                w.WorkDate,
                w.Hours,
                w.Content,
                w.Status,
                w.UserId,
                UserName = _db.SysUsers.Where(u => u.Id == w.UserId).Select(u => u.RealName).FirstOrDefault() ?? "—",
                ProjectName = _db.Projects.Where(p => p.Id == w.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "—",
                TaskTitle = _db.Tasks.Where(t => t.Id == w.TaskId).Select(t => t.TaskTitle).FirstOrDefault() ?? "—"
            })
            .ToList()
            .Select(w => (IReadOnlyList<object?>)new object?[]
            {
                w.WorkDate.ToString("yyyy-MM-dd"),
                w.UserName,
                w.ProjectName,
                w.TaskTitle,
                w.Hours,
                Math.Round(w.Hours * rates.GetValueOrDefault(w.UserId, 0), 2),
                w.Content,
                WorklogStatusName(w.Status)
            })
            .ToList();

        return SimpleXlsx.Build("工时报表",
            new[] { "工作日期", "填报人", "所属项目", "关联任务", "工时", "人工成本", "工作内容", "审批状态" }, rows);
    }

    public byte[] BuildRisksXlsx(long? projectId)
    {
        var risks = _db.Risks.AsQueryable();
        if (projectId.HasValue) risks = risks.Where(r => r.ProjectId == projectId.Value);

        var rows = risks
            .OrderByDescending(r => r.Level)
            .Select(r => new
            {
                ProjectName = _db.Projects.Where(p => p.Id == r.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "—",
                r.Title,
                r.Category,
                r.Probability,
                r.Impact,
                r.Level,
                OwnerName = _db.SysUsers.Where(u => u.Id == r.OwnerUserId).Select(u => u.RealName).FirstOrDefault() ?? "—",
                r.Status,
                r.Mitigation,
                r.CreateTime
            })
            .ToList()
            .Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.ProjectName,
                r.Title,
                r.Category,
                r.Probability,
                r.Impact,
                r.Level,
                RiskLevelName(r.Level),
                r.OwnerName,
                r.Status switch { 0 => "已识别", 1 => "应对中", 2 => "已关闭", _ => "未知" },
                r.Mitigation ?? "",
                r.CreateTime.ToString("yyyy-MM-dd")
            })
            .ToList();

        return SimpleXlsx.Build("风险台账",
            new[] { "项目", "风险标题", "类别", "概率", "影响", "等级分", "等级", "责任人", "状态", "应对措施", "登记日期" }, rows);
    }

    public byte[] BuildProjectSummaryXlsx()
    {
        var projects = _db.Projects.OrderBy(p => p.Id).ToList();
        var tasks = _db.Tasks.ToList();
        var logs = _db.Worklogs.Where(w => w.Status == 1).ToList();
        var risks = _db.Risks.ToList();
        var budgets = _db.BudgetItems.ToList();
        var rates = _db.SysUsers.Select(u => new { u.Id, u.HourlyRate }).ToList().ToDictionary(x => x.Id, x => x.HourlyRate);

        var rows = projects.Select(p =>
        {
            var projectTasks = tasks.Where(t => t.ProjectId == p.Id).ToList();
            var projectLogs = logs.Where(w => w.ProjectId == p.Id).ToList();
            var laborCost = Math.Round(projectLogs.Sum(w => w.Hours * rates.GetValueOrDefault(w.UserId, 0)), 2);
            var budgetTotal = budgets.Where(b => b.ProjectId == p.Id).Sum(b => b.BudgetAmount);
            var actualTotal = budgets.Where(b => b.ProjectId == p.Id).Sum(b => b.ActualAmount);

            return (IReadOnlyList<object?>)new object?[]
            {
                p.ProjectName,
                p.ProjectCode ?? "",
                p.StartDate?.ToString("yyyy-MM-dd") ?? "",
                p.EndDate?.ToString("yyyy-MM-dd") ?? "",
                p.Progress,
                projectTasks.Count,
                projectTasks.Count(t => t.Status == Core.Enums.TaskStatusEnum.Finished),
                Math.Round(projectLogs.Sum(w => w.Hours), 2),
                laborCost,
                Math.Round(budgetTotal, 2),
                Math.Round(actualTotal, 2),
                risks.Count(r => r.ProjectId == p.Id && r.Status != 2),
                risks.Count(r => r.ProjectId == p.Id && r.Level >= 10 && r.Status != 2)
            };
        }).ToList();

        return SimpleXlsx.Build("项目汇总",
            new[] { "项目名称", "项目编号", "开始日期", "结束日期", "进度(%)", "任务数", "已完成任务", "已批工时", "人工成本", "预算合计", "实际合计", "未关闭风险", "高风险" }, rows);
    }

    private static string StatusName(Core.Enums.TaskStatusEnum status) => status switch
    {
        Core.Enums.TaskStatusEnum.WaitStart => "待开始",
        Core.Enums.TaskStatusEnum.Running => "进行中",
        Core.Enums.TaskStatusEnum.Finished => "已完成",
        _ => "逾期"
    };

    private static string PriorityName(int priority) => priority switch { 3 => "高", 2 => "中", _ => "低" };

    private static string WorklogStatusName(int status) => status switch { 0 => "待审批", 1 => "已通过", 2 => "已驳回", _ => "未知" };

    private static string RiskLevelName(int level) => level switch { <= 4 => "低", <= 9 => "中", <= 15 => "高", _ => "严重" };
}
