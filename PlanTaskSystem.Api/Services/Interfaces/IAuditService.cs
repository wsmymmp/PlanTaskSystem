using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>操作审计</summary>
public interface IAuditService
{
    Task AddAsync(string module, string action, long operatorId, string operatorName, string? roleCode, int statusCode, string? detail, string? ip);

    Task<ApiResult<PageResult<AuditLogDto>>> GetPageAsync(PageQuery query, string? module, long? operatorId, DateTime? start, DateTime? end);
}
