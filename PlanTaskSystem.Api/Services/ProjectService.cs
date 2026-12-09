using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Core.Enums;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 项目管理实现
/// </summary>
public class ProjectService : IProjectService
{
    private readonly AppDbContext _db;

    public ProjectService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult> SaveProjectAsync(ProjectSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ProjectName))
            return ApiResult.Fail("项目名称不能为空");
        if (dto.ProjectName.Length > 100)
            return ApiResult.Fail("项目名称不能超过 100 字");
        if (dto.Progress is < 0 or > 100)
            return ApiResult.Fail("进度必须在 0~100 之间");
        if (dto.StartDate.HasValue && dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
            return ApiResult.Fail("结束日期不能早于开始日期");

        var ownerExists = await _db.SysUsers.AnyAsync(u => u.Id == dto.OwnerUserId);
        if (!ownerExists) return ApiResult.Fail("项目负责人不存在");

        if (!string.IsNullOrWhiteSpace(dto.ProjectCode))
        {
            var code = dto.ProjectCode.Trim();
            var codeExists = await _db.Projects.AnyAsync(p => p.ProjectCode == code && p.Id != dto.Id);
            if (codeExists) return ApiResult.Fail("项目编号已存在");
        }

        if (dto.Id == 0)
        {
            _db.Projects.Add(new Project
            {
                ProjectName = dto.ProjectName.Trim(),
                ProjectCode = dto.ProjectCode,
                ProjectDesc = dto.ProjectDesc,
                OwnerUserId = dto.OwnerUserId,
                TeamId = dto.TeamId,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Status = dto.Status,
                Progress = dto.Progress
            });
        }
        else
        {
            var project = await _db.Projects.FindAsync(dto.Id);
            if (project == null) return ApiResult.Fail("项目不存在");

            project.ProjectName = dto.ProjectName.Trim();
            project.ProjectCode = dto.ProjectCode;
            project.ProjectDesc = dto.ProjectDesc;
            project.OwnerUserId = dto.OwnerUserId;
            project.TeamId = dto.TeamId;
            project.StartDate = dto.StartDate;
            project.EndDate = dto.EndDate;
            project.Status = dto.Status;
            project.Progress = dto.Progress;
            project.UpdateTime = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("项目保存成功");
    }

    public async Task<ApiResult> DeleteProjectAsync(long id)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project == null) return ApiResult.Fail("项目不存在");

        // 修复：原实现直接删项目，任务会变成悬空数据（ProjectId 指向已删除项目）
        var taskCount = await _db.Tasks.CountAsync(t => t.ProjectId == id);
        if (taskCount > 0)
            return ApiResult.Fail($"项目下仍有 {taskCount} 个任务，请先删除或转派任务");

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<PageResult<ProjectDto>>> GetProjectPageAsync(PageQuery dto, int? status)
    {
        var query = _db.Projects.AsQueryable();

        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var kw = dto.Keyword.Trim();
            query = query.Where(p => p.ProjectName.Contains(kw) || (p.ProjectCode != null && p.ProjectCode.Contains(kw)));
        }

        if (status.HasValue)
            query = query.Where(p => (int)p.Status == status.Value);

        var total = await query.CountAsync();

        // 左连接负责人：原实现用内连接，负责人被删后项目会整条消失
        var list = await query
            .OrderByDescending(p => p.UpdateTime)
            .Skip(dto.Skip)
            .Take(dto.PageSize)
            .Select(p => new ProjectDto
            {
                Id = p.Id,
                ProjectName = p.ProjectName,
                ProjectCode = p.ProjectCode,
                ProjectDesc = p.ProjectDesc,
                OwnerUserId = p.OwnerUserId,
                OwnerRealName = _db.SysUsers.Where(u => u.Id == p.OwnerUserId).Select(u => u.RealName).FirstOrDefault() ?? "",
                TeamId = p.TeamId,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                Status = p.Status,
                Progress = p.Progress
            })
            .ToListAsync();

        return ApiResult<PageResult<ProjectDto>>.Ok(new PageResult<ProjectDto> { Total = total, List = list });
    }
}
