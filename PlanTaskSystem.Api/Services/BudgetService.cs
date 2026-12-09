using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 预算管理：科目预算与实际发生额，人力科目由已通过工时自动汇总
/// </summary>
public class BudgetService : IBudgetService
{
    private static readonly string[] Categories = { "人力", "采购", "差旅", "外包", "其他" };

    private readonly AppDbContext _db;

    public BudgetService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult> SaveAsync(BudgetSaveDto dto)
    {
        if (!Categories.Contains(dto.Category)) return ApiResult.Fail($"预算科目必须是：{string.Join(" / ", Categories)}");
        if (dto.BudgetAmount < 0) return ApiResult.Fail("预算金额不能为负数");
        if (dto.ActualAmount < 0) return ApiResult.Fail("实际金额不能为负数");
        if (!await _db.Projects.AnyAsync(p => p.Id == dto.ProjectId))
            return ApiResult.Fail("所属项目不存在");

        var duplicated = await _db.BudgetItems
            .AnyAsync(b => b.ProjectId == dto.ProjectId && b.Category == dto.Category && b.Id != dto.Id);
        if (duplicated) return ApiResult.Fail("该项目下该预算科目已存在，请直接修改");

        if (dto.Id == 0)
        {
            _db.BudgetItems.Add(new BudgetItem
            {
                ProjectId = dto.ProjectId,
                Category = dto.Category,
                BudgetAmount = Math.Round(dto.BudgetAmount, 2),
                ActualAmount = Math.Round(dto.ActualAmount, 2),
                Remark = dto.Remark
            });
        }
        else
        {
            var item = await _db.BudgetItems.FindAsync(dto.Id);
            if (item == null) return ApiResult.Fail("预算科目不存在");

            item.Category = dto.Category;
            item.BudgetAmount = Math.Round(dto.BudgetAmount, 2);
            item.ActualAmount = Math.Round(dto.ActualAmount, 2);
            item.Remark = dto.Remark;
            item.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("预算保存成功");
    }

    public async Task<ApiResult> DeleteAsync(long id)
    {
        var item = await _db.BudgetItems.FindAsync(id);
        if (item == null) return ApiResult.Fail("预算科目不存在");
        if (item.Category == "人力") return ApiResult.Fail("「人力」科目由工时审批自动汇总，不允许删除");

        _db.BudgetItems.Remove(item);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<BudgetDto>>> GetPageAsync(PageQuery query, long? projectId)
    {
        var q = _db.BudgetItems.AsQueryable();
        if (projectId.HasValue) q = q.Where(b => b.ProjectId == projectId.Value);

        var total = await q.CountAsync();

        var raw = await q
            .OrderBy(b => b.ProjectId)
            .ThenBy(b => b.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(b => new
            {
                b.Id,
                b.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == b.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                b.Category,
                b.BudgetAmount,
                b.ActualAmount,
                b.Remark
            })
            .ToListAsync();

        var list = raw.Select(x => new BudgetDto
        {
            Id = x.Id,
            ProjectId = x.ProjectId,
            ProjectName = x.ProjectName,
            Category = x.Category,
            BudgetAmount = x.BudgetAmount,
            ActualAmount = x.ActualAmount,
            UsageRate = x.BudgetAmount <= 0 ? 0 : (int)Math.Round(x.ActualAmount * 100.0 / x.BudgetAmount),
            Remark = x.Remark
        }).ToList();

        return ApiResult<PageResult<BudgetDto>>.Ok(new PageResult<BudgetDto> { Total = total, List = list });
    }

    public async Task<ApiResult<BudgetSummaryDto>> GetSummaryAsync(long projectId)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        if (project == null) return ApiResult<BudgetSummaryDto>.Fail("项目不存在");

        var items = await _db.BudgetItems.Where(b => b.ProjectId == projectId).ToListAsync();

        var laborLogs = await _db.Worklogs
            .Where(w => w.ProjectId == projectId && w.Status == 1)
            .ToListAsync();
        var rates = await _db.SysUsers.ToDictionaryAsync(u => u.Id, u => u.HourlyRate);
        var laborCost = Math.Round(laborLogs.Sum(w => w.Hours * rates.GetValueOrDefault(w.UserId, 0)), 2);

        var summary = new BudgetSummaryDto
        {
            ProjectId = projectId,
            ProjectName = project.ProjectName,
            BudgetTotal = Math.Round(items.Sum(i => i.BudgetAmount), 2),
            ActualTotal = Math.Round(items.Sum(i => i.ActualAmount), 2),
            LaborCost = laborCost,
            Items = items.Select(i => new BudgetDto
            {
                Id = i.Id,
                ProjectId = i.ProjectId,
                ProjectName = project.ProjectName,
                Category = i.Category,
                BudgetAmount = i.BudgetAmount,
                ActualAmount = i.ActualAmount,
                UsageRate = i.BudgetAmount <= 0 ? 0 : (int)Math.Round(i.ActualAmount * 100.0 / i.BudgetAmount),
                Remark = i.Remark
            }).ToList()
        };

        summary.UsageRate = summary.BudgetTotal <= 0 ? 0 : (int)Math.Round(summary.ActualTotal * 100.0 / summary.BudgetTotal);

        return ApiResult<BudgetSummaryDto>.Ok(summary);
    }
}
