using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PlanTaskSystem.Api.Core.Options;

namespace PlanTaskSystem.Api.Extensions;

public static class JwtExtension
{
    /// <summary>
    /// 注册 JWT 认证服务。
    /// 关键点：MapInboundClaims = false 且 RoleClaimType = "role"，
    /// 否则默认映射会把 role 改写成 ClaimTypes.Role 长 URI，[Authorize(Roles=...)] 会恒 403。
    /// </summary>
    public static IServiceCollection AddJwtAuth(this IServiceCollection services, IConfiguration cfg)
    {
        var opt = cfg.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = opt.Issuer,
                    ValidAudience = opt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opt.SecretKey)),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    RoleClaimType = "role",
                    NameClaimType = "realName",
                    ClockSkew = TimeSpan.FromMinutes(2)
                };
            });

        return services;
    }
}
