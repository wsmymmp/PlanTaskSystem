using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Services.Interfaces;

namespace PlanTaskSystem.Api.Services;

/// <summary>站内通知实现</summary>
public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;

    public NotificationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(long userId, string title, string content, string type, string? link)
    {
        if (userId <= 0) return;

        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Content = content,
            Type = type,
            Link = link,
            IsRead = 0,
            CreateTime = DateTime.Now
        });

        await _db.SaveChangesAsync();
    }

    public async Task<int> AddToRolesAsync(IEnumerable<string> roleCodes, string title, string content, string type, string? link, long excludeUserId)
    {
        var codes = roleCodes.ToList();
        var userIds = await _db.SysUsers
            .Where(u => codes.Contains(u.RoleCode) && u.Id != excludeUserId && u.Status == 1)
            .Select(u => u.Id)
            .ToListAsync();

        foreach (var userId in userIds)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = userId,
                Title = title,
                Content = content,
                Type = type,
                Link = link,
                IsRead = 0,
                CreateTime = DateTime.Now
            });
        }

        if (userIds.Count > 0) await _db.SaveChangesAsync();
        return userIds.Count;
    }

    public async Task<ApiResult<List<NotificationDto>>> GetListAsync(long userId, bool unreadOnly)
    {
        var q = _db.Notifications.Where(n => n.UserId == userId);
        if (unreadOnly) q = q.Where(n => n.IsRead == 0);

        var list = await q
            .OrderByDescending(n => n.CreateTime)
            .Take(100)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Content = n.Content,
                Type = n.Type,
                IsRead = n.IsRead,
                Link = n.Link,
                CreateTime = n.CreateTime
            })
            .ToListAsync();

        return ApiResult<List<NotificationDto>>.Ok(list);
    }

    public async Task<ApiResult> MarkReadAsync(long id, long userId)
    {
        var notification = await _db.Notifications.FindAsync(id);
        if (notification == null) return ApiResult.Fail("通知不存在");
        if (notification.UserId != userId) return ApiResult.Fail("只能操作自己的通知");

        notification.IsRead = 1;
        await _db.SaveChangesAsync();
        return ApiResult.Ok("已标记为已读");
    }

    public async Task<ApiResult> MarkAllReadAsync(long userId)
    {
        var count = await _db.Notifications
            .Where(n => n.UserId == userId && n.IsRead == 0)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, 1));

        return ApiResult.Ok($"已全部标为已读（{count} 条）");
    }

    public async Task<ApiResult<int>> UnreadCountAsync(long userId)
    {
        var count = await _db.Notifications.CountAsync(n => n.UserId == userId && n.IsRead == 0);
        return ApiResult<int>.Ok(count);
    }
}
