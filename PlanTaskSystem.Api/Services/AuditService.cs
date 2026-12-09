using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>操作审计实现</summary>
public class AuditService : IAuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(string module, string action, long operatorId, string operatorName, string? roleCode, int statusCode, string? detail, string? ip)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Module = module,
            Action = action,
            OperatorId = operatorId,
            OperatorName = operatorName,
            RoleCode = roleCode,
            StatusCode = statusCode,
            Detail = detail,
            Ip = ip,
            CreateTime = DateTime.Now
        });

        await _db.SaveChangesAsync();
    }

    public async Task<ApiResult<PageResult<AuditLogDto>>> GetPageAsync(PageQuery query, string? module, long? operatorId, DateTime? start, DateTime? end)
    {
        var q = _db.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(module))
        {
            var m = module.Trim();
            q = q.Where(a => a.Module == m);
        }

        if (operatorId.HasValue) q = q.Where(a => a.OperatorId == operatorId.Value);
        if (start.HasValue) q = q.Where(a => a.CreateTime >= start.Value.Date);
        if (end.HasValue) q = q.Where(a => a.CreateTime < end.Value.Date.AddDays(1));

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var kw = query.Keyword.Trim();
            q = q.Where(a => a.Action.Contains(kw) || a.OperatorName.Contains(kw));
        }

        var total = await q.CountAsync();

        var list = await q
            .OrderByDescending(a => a.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                Module = a.Module,
                Action = a.Action,
                OperatorId = a.OperatorId,
                OperatorName = a.OperatorName,
                RoleCode = a.RoleCode,
                StatusCode = a.StatusCode,
                Detail = a.Detail,
                Ip = a.Ip,
                CreateTime = a.CreateTime
            })
            .ToListAsync();

        return ApiResult<PageResult<AuditLogDto>>.Ok(new PageResult<AuditLogDto> { Total = total, List = list });
    }
}
