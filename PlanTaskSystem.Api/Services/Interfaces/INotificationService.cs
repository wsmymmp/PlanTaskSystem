using PlanTaskSystem.Api.Core.Dtos;

namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>站内通知</summary>
public interface INotificationService
{
    Task AddAsync(long userId, string title, string content, string type, string? link);

    Task<int> AddToRolesAsync(IEnumerable<string> roleCodes, string title, string content, string type, string? link, long excludeUserId);

    Task<ApiResult<List<NotificationDto>>> GetListAsync(long userId, bool unreadOnly);

    Task<ApiResult> MarkReadAsync(long id, long userId);

    Task<ApiResult> MarkAllReadAsync(long userId);

    Task<ApiResult<int>> UnreadCountAsync(long userId);
}
