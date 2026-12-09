namespace PlanTaskSystem.Api.Core.Options;

/// <summary>
/// JWT 配置项（对应 appsettings.json 中的 Jwt 节点）
/// </summary>
public class JwtOptions
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpireMinutes { get; set; }
}
