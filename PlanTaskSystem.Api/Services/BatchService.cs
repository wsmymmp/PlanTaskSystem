using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>批次管理实现</summary>
public class BatchService : IBatchService
{
    private readonly AppDbContext _db;

    public BatchService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult> SaveAsync(BatchSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.BatchNo)) return ApiResult.Fail("批次号不能为空");
        if (dto.BatchNo.Length > 50) return ApiResult.Fail("批次号不能超过 50 字");
        if (dto.PlanQty <= 0) return ApiResult.Fail("计划数量必须大于 0");
        if (dto.DoneQty < 0) return ApiResult.Fail("完成数量不能为负数");
        if (dto.Status is < 0 or > 3) return ApiResult.Fail("批次状态不合法");
        if (dto.StartDate.HasValue && dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
            return ApiResult.Fail("结束日期不能早于开始日期");

        if (!await _db.Projects.AnyAsync(p => p.Id == dto.ProjectId))
            return ApiResult.Fail("所属项目不存在");

        var batchNo = dto.BatchNo.Trim();
        if (await _db.Batches.AnyAsync(b => b.BatchNo == batchNo && b.Id != dto.Id))
            return ApiResult.Fail("批次号已存在");

        if (dto.Id == 0)
        {
            _db.Batches.Add(new Core.Entities.Batch
            {
                BatchNo = batchNo,
                ProjectId = dto.ProjectId,
                TaskId = dto.TaskId,
                PlanQty = dto.PlanQty,
                DoneQty = dto.DoneQty,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Status = dto.Status,
                Remark = dto.Remark
            });
        }
        else
        {
            var batch = await _db.Batches.FindAsync(dto.Id);
            if (batch == null) return ApiResult.Fail("批次不存在");

            batch.BatchNo = batchNo;
            batch.ProjectId = dto.ProjectId;
            batch.TaskId = dto.TaskId;
            batch.PlanQty = dto.PlanQty;
            batch.DoneQty = dto.DoneQty;
            batch.StartDate = dto.StartDate;
            batch.EndDate = dto.EndDate;
            batch.Status = dto.Status;
            batch.Remark = dto.Remark;
            batch.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("批次保存成功");
    }

    public async Task<ApiResult> DeleteAsync(long id)
    {
        var batch = await _db.Batches.FindAsync(id);
        if (batch == null) return ApiResult.Fail("批次不存在");

        _db.Batches.Remove(batch);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<BatchDto>>> GetPageAsync(PageQuery query, long? projectId, int? status)
    {
        var q = _db.Batches.AsQueryable();
        if (projectId.HasValue) q = q.Where(b => b.ProjectId == projectId.Value);
        if (status.HasValue) q = q.Where(b => b.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var kw = query.Keyword.Trim();
            q = q.Where(b => b.BatchNo.Contains(kw));
        }

        var total = await q.CountAsync();

        var raw = await q
            .OrderByDescending(b => b.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(b => new
            {
                b.Id,
                b.BatchNo,
                b.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == b.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                b.TaskId,
                TaskTitle = _db.Tasks.Where(t => t.Id == b.TaskId).Select(t => t.TaskTitle).FirstOrDefault() ?? "",
                b.PlanQty,
                b.DoneQty,
                b.StartDate,
                b.EndDate,
                b.Status,
                b.Remark
            })
            .ToListAsync();

        var list = raw.Select(x => new BatchDto
        {
            Id = x.Id,
            BatchNo = x.BatchNo,
            ProjectId = x.ProjectId,
            ProjectName = x.ProjectName,
            TaskId = x.TaskId,
            TaskTitle = x.TaskTitle,
            PlanQty = x.PlanQty,
            DoneQty = x.DoneQty,
            Progress = x.PlanQty <= 0 ? 0 : (int)Math.Round(x.DoneQty * 100.0 / x.PlanQty),
            StartDate = x.StartDate,
            EndDate = x.EndDate,
            Status = x.Status,
            Remark = x.Remark
        }).ToList();

        return ApiResult<PageResult<BatchDto>>.Ok(new PageResult<BatchDto> { Total = total, List = list });
    }
}
