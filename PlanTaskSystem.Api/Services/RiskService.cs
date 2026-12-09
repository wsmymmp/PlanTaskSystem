using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 项目风险台账：指数法评估（概率 × 影响），严重风险自动通知项目经理
/// </summary>
public class RiskService : IRiskService
{
    private static readonly string[] Categories = { "进度", "成本", "质量", "资源", "技术", "其他" };

    private readonly AppDbContext _db;
    private readonly INotificationService _notify;

    public RiskService(AppDbContext db, INotificationService notify)
    {
        _db = db;
        _notify = notify;
    }

    public static string LevelName(int level) => level switch
    {
        <= 4 => "低",
        <= 9 => "中",
        <= 15 => "高",
        _ => "严重"
    };

    public async Task<ApiResult> SaveAsync(RiskSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) return ApiResult.Fail("风险标题不能为空");
        if (dto.Title.Length > 100) return ApiResult.Fail("风险标题不能超过 100 字");
        if (!Categories.Contains(dto.Category)) return ApiResult.Fail($"风险类别必须是：{string.Join(" / ", Categories)}");
        if (dto.Probability is < 1 or > 5) return ApiResult.Fail("发生概率必须在 1~5 之间");
        if (dto.Impact is < 1 or > 5) return ApiResult.Fail("影响程度必须在 1~5 之间");
        if (dto.Status is < 0 or > 2) return ApiResult.Fail("风险状态不合法");

        if (!await _db.Projects.AnyAsync(p => p.Id == dto.ProjectId))
            return ApiResult.Fail("所属项目不存在");

        if (!await _db.SysUsers.AnyAsync(u => u.Id == dto.OwnerUserId))
            return ApiResult.Fail("风险责任人不存在");

        var level = dto.Probability * dto.Impact;

        if (dto.Id == 0)
        {
            _db.Risks.Add(new Risk
            {
                ProjectId = dto.ProjectId,
                Title = dto.Title.Trim(),
                Category = dto.Category,
                Probability = dto.Probability,
                Impact = dto.Impact,
                Level = level,
                OwnerUserId = dto.OwnerUserId,
                Status = dto.Status,
                Mitigation = dto.Mitigation,
                CloseDate = dto.Status == 2 ? DateTime.Now.Date : null
            });
        }
        else
        {
            var risk = await _db.Risks.FindAsync(dto.Id);
            if (risk == null) return ApiResult.Fail("风险记录不存在");

            risk.ProjectId = dto.ProjectId;
            risk.Title = dto.Title.Trim();
            risk.Category = dto.Category;
            risk.Probability = dto.Probability;
            risk.Impact = dto.Impact;
            risk.Level = level;
            risk.OwnerUserId = dto.OwnerUserId;
            risk.Status = dto.Status;
            risk.Mitigation = dto.Mitigation;
            risk.CloseDate = dto.Status == 2 ? (risk.CloseDate ?? DateTime.Now.Date) : null;
            risk.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();

        if (level >= 16 && dto.Status != 2)
        {
            await _notify.AddToRolesAsync(new[] { "admin", "manager" },
                "严重风险预警",
                $"项目「{await ProjectNameAsync(dto.ProjectId)}」出现严重风险：{dto.Title}（等级 {level}）",
                "risk", "/risk", 0);
        }

        return ApiResult.Ok("风险已保存");
    }

    public async Task<ApiResult> DeleteAsync(long id)
    {
        var risk = await _db.Risks.FindAsync(id);
        if (risk == null) return ApiResult.Fail("风险记录不存在");

        _db.Risks.Remove(risk);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<RiskDto>>> GetPageAsync(PageQuery query, long? projectId, int? status, string? level)
    {
        var q = _db.Risks.AsQueryable();

        if (projectId.HasValue) q = q.Where(r => r.ProjectId == projectId.Value);
        if (status.HasValue) q = q.Where(r => r.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(level))
        {
            q = level switch
            {
                "低" => q.Where(r => r.Level <= 4),
                "中" => q.Where(r => r.Level >= 5 && r.Level <= 9),
                "高" => q.Where(r => r.Level >= 10 && r.Level <= 15),
                "严重" => q.Where(r => r.Level >= 16),
                _ => q
            };
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var kw = query.Keyword.Trim();
            q = q.Where(r => r.Title.Contains(kw) || (r.Mitigation != null && r.Mitigation.Contains(kw)));
        }

        var total = await q.CountAsync();

        var raw = await q
            .OrderByDescending(r => r.Level)
            .ThenByDescending(r => r.Id)
            .Skip(query.Skip)
            .Take(query.PageSize)
            .Select(r => new
            {
                r.Id,
                r.ProjectId,
                ProjectName = _db.Projects.Where(p => p.Id == r.ProjectId).Select(p => p.ProjectName).FirstOrDefault() ?? "",
                r.Title,
                r.Category,
                r.Probability,
                r.Impact,
                r.Level,
                r.OwnerUserId,
                OwnerName = _db.SysUsers.Where(u => u.Id == r.OwnerUserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                r.Status,
                r.Mitigation,
                r.CloseDate,
                r.CreateTime
            })
            .ToListAsync();

        var list = raw.Select(x => new RiskDto
        {
            Id = x.Id,
            ProjectId = x.ProjectId,
            ProjectName = x.ProjectName,
            Title = x.Title,
            Category = x.Category,
            Probability = x.Probability,
            Impact = x.Impact,
            Level = x.Level,
            LevelName = LevelName(x.Level),
            OwnerUserId = x.OwnerUserId,
            OwnerName = x.OwnerName,
            Status = x.Status,
            StatusName = x.Status switch { 0 => "已识别", 1 => "应对中", 2 => "已关闭", _ => "未知" },
            Mitigation = x.Mitigation,
            CloseDate = x.CloseDate,
            CreateTime = x.CreateTime
        }).ToList();

        return ApiResult<PageResult<RiskDto>>.Ok(new PageResult<RiskDto> { Total = total, List = list });
    }

    private async Task<string> ProjectNameAsync(long projectId)
    {
        return await _db.Projects.Where(p => p.Id == projectId).Select(p => p.ProjectName).FirstOrDefaultAsync() ?? $"#{projectId}";
    }
}
