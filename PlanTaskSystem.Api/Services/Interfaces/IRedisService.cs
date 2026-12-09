namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>
/// Redis 缓存与分布式锁接口
/// </summary>
public interface IRedisService
{
    Task SetAsync<T>(string key, T value, TimeSpan expire);

    Task<T?> GetAsync<T>(string key);

    Task RemoveAsync(string key);

    Task<bool> LockAsync(string lockKey, string lockValue, int expireMs);

    Task UnLockAsync(string lockKey, string lockValue);
}
