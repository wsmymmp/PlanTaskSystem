using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PlanTaskSystem.Api.Core.Options;
using PlanTaskSystem.Api.Services.Interfaces;
using StackExchange.Redis;

namespace PlanTaskSystem.Api.Infrastructure;

/// <summary>
/// 缓存与锁封装。
/// 1) Redis:Enabled=true  → 使用 Redis 缓存 + SET NX EX 分布式锁；
/// 2) Redis:Enabled=false → 使用进程内缓存 + 进程内信号量锁（无需安装 Redis）。
/// 修复点：ConnectionMultiplexer 全局复用（原实现对每次加锁都新建连接且从不释放，必然连接泄漏）。
/// </summary>
public class RedisService : IRedisService, IDisposable
{
    private readonly RedisOptions _opt;
    private readonly ConcurrentDictionary<string, CacheEntry> _memory = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _localLocks = new();
    private readonly object _connLock = new();
    private IConnectionMultiplexer? _conn;
    private bool _disposed;

    private sealed record CacheEntry(string Json, DateTime ExpireAt);

    public RedisService(IOptions<RedisOptions> opt)
    {
        _opt = opt.Value;
    }

    private IConnectionMultiplexer Connection
    {
        get
        {
            if (_conn != null) return _conn;
            lock (_connLock)
            {
                _conn ??= ConnectionMultiplexer.Connect(_opt.ConnectionString);
                return _conn;
            }
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expire)
    {
        var json = JsonSerializer.Serialize(value);
        if (_opt.Enabled)
        {
            await Connection.GetDatabase().StringSetAsync(key, json, expire);
            return;
        }

        _memory[key] = new CacheEntry(json, DateTime.UtcNow.Add(expire));
        await Task.CompletedTask;
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        string? json;
        if (_opt.Enabled)
        {
            json = await Connection.GetDatabase().StringGetAsync(key);
        }
        else
        {
            var entry = _memory.GetValueOrDefault(key);
            json = entry == null || entry.ExpireAt <= DateTime.UtcNow ? null : entry.Json;
            if (json == null) _memory.TryRemove(key, out _);
        }

        return string.IsNullOrEmpty(json) ? default : JsonSerializer.Deserialize<T>(json);
    }

    public async Task RemoveAsync(string key)
    {
        if (_opt.Enabled) await Connection.GetDatabase().KeyDeleteAsync(key);
        else _memory.TryRemove(key, out _);
    }

    public async Task<bool> LockAsync(string lockKey, string lockValue, int expireMs)
    {
        if (_opt.Enabled)
        {
            return await Connection.GetDatabase().StringSetAsync(lockKey, lockValue,
                TimeSpan.FromMilliseconds(expireMs), When.NotExists);
        }

        var semaphore = _localLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
        return semaphore.Wait(0);
    }

    public async Task UnLockAsync(string lockKey, string lockValue)
    {
        if (_opt.Enabled)
        {
            const string script = @"if redis.call('get',KEYS[1]) == ARGV[1] then
                                       return redis.call('del',KEYS[1])
                                   else
                                       return 0
                                   end";
            await Connection.GetDatabase().ScriptEvaluateAsync(script,
                new RedisKey[] { lockKey }, new RedisValue[] { lockValue });
            return;
        }

        var semaphore = _localLocks.GetValueOrDefault(lockKey);
        semaphore?.Release();
        await Task.CompletedTask;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _conn?.Dispose();
        foreach (var s in _localLocks.Values) s.Dispose();
        GC.SuppressFinalize(this);
    }
}
