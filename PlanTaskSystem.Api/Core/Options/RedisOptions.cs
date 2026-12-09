namespace PlanTaskSystem.Api.Core.Options;

/// <summary>
/// Redis 配置项（对应 appsettings.json 中的 Redis 节点）
/// Enabled=false 时自动退化为进程内缓存 + 进程内锁，无需安装 Redis 即可运行
/// </summary>
public class RedisOptions
{
    public bool Enabled { get; set; }

    public string ConnectionString { get; set; } = string.Empty;

    public int ExpireMinute { get; set; } = 30;
}
