using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>
/// 标签管理实现
/// </summary>
public class TagService : ITagService
{
    private static readonly Regex ColorRegex = new("^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$", RegexOptions.Compiled);

    private readonly AppDbContext _db;

    public TagService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResult> SaveTagAsync(TagSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TagName))
            return ApiResult.Fail("标签名称不能为空");
        if (dto.TagName.Length > 20)
            return ApiResult.Fail("标签名称不能超过 20 字");
        if (string.IsNullOrWhiteSpace(dto.Color) || !ColorRegex.IsMatch(dto.Color))
            return ApiResult.Fail("颜色需为 #RGB 或 #RRGGBB 格式");

        if (dto.Id == 0)
        {
            var nameExists = await _db.Tags.AnyAsync(t => t.TagName == dto.TagName.Trim());
            if (nameExists) return ApiResult.Fail("标签名称已存在");

            _db.Tags.Add(new Tag
            {
                TagName = dto.TagName.Trim(),
                Color = dto.Color,
                TagType = dto.TagType
            });
        }
        else
        {
            var tag = await _db.Tags.FindAsync(dto.Id);
            if (tag == null) return ApiResult.Fail("标签不存在");

            tag.TagName = dto.TagName.Trim();
            tag.Color = dto.Color;
            tag.TagType = dto.TagType;
        }

        await _db.SaveChangesAsync();
        return ApiResult.Ok("标签保存成功");
    }

    public async Task<ApiResult> DeleteTagAsync(long id)
    {
        var tag = await _db.Tags.FindAsync(id);
        if (tag == null) return ApiResult.Fail("标签不存在");

        _db.Tags.Remove(tag);
        await _db.SaveChangesAsync();
        return ApiResult.Ok("删除成功");
    }

    public async Task<ApiResult<List<TagDto>>> GetTagListAsync()
    {
        var list = await _db.Tags
            .OrderBy(x => x.Id)
            .Select(x => new TagDto
            {
                Id = x.Id,
                TagName = x.TagName,
                Color = x.Color,
                TagType = x.TagType
            })
            .ToListAsync();

        return ApiResult<List<TagDto>>.Ok(list);
    }
}
