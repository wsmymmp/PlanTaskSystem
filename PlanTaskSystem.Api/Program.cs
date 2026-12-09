using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Dtos;
using PlanTaskSystem.Api.Core.Options;
using PlanTaskSystem.Api.Core.Serialization;
using PlanTaskSystem.Api.Extensions;
using PlanTaskSystem.Api.Infrastructure;
using PlanTaskSystem.Api.Middleware;
using PlanTaskSystem.Api.Services;
using PlanTaskSystem.Api.Services.Interfaces;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ============ 数据库：SQLite（默认，开箱即跑）/ MySQL（改 Provider 即可切换） ============
var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
var isMySql = provider.Equals("MySql", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    if (isMySql)
    {
        var conn = builder.Configuration["Database:MySqlConnectionString"];
        // 固定版本号而非 AutoDetect：避免数据库不可用时启动直接崩
        opt.UseMySql(conn, new MySqlServerVersion(new Version(8, 0, 21)));
    }
    else
    {
        var conn = builder.Configuration["Database:SqliteConnectionString"] ?? "Data Source=plantask.db";
        opt.UseSqlite(conn);
    }
});

// ============ 强类型选项 ============
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection("Redis"));

// ============ 缓存与锁（Redis 关闭时自动退化为进程内实现） ============
builder.Services.AddSingleton<IRedisService, RedisService>();

// ============ JWT 认证 ============
builder.Services.AddJwtAuth(builder.Configuration);

// ============ 业务服务注入 ============
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITagService, TagService>();
builder.Services.AddScoped<IProjectChangeService, ProjectChangeService>();
builder.Services.AddScoped<IStatService, StatService>();

// ---------- 17 模块新增服务 ----------
builder.Services.AddScoped<IGanttService, GanttService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IWorklogService, WorklogService>();
builder.Services.AddScoped<IRiskService, RiskService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IMilestoneService, MilestoneService>();
builder.Services.AddScoped<IBatchService, BatchService>();
builder.Services.AddScoped<IBudgetService, BudgetService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IExportService, ExportService>();

// ============ MVC：模型校验失败也返回 ApiResult 结构 ============
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new FlexibleDateTimeConverter()))
    .ConfigureApiBehaviorOptions(o =>
    {
        o.InvalidModelStateResponseFactory = ctx =>
        {
            // 把字段名一并返回，避免只看到 "The dto field is required" 却不知道是哪个字段
            var firstError = ctx.ModelState
                .Where(kv => kv.Value?.Errors.Count > 0)
                .Select(kv => new { Field = kv.Key, Error = kv.Value!.Errors[0].ErrorMessage })
                .FirstOrDefault();
            var msg = firstError == null
                ? "请求参数不合法"
                : firstError.Field is "dto" or "$" or ""
                    ? "请求体格式不正确，请检查字段类型与日期格式（日期支持 yyyy-MM-dd HH:mm:ss）"
                    : $"{firstError.Field}: {firstError.Error}";
            return new BadRequestObjectResult(ApiResult.Fail(msg));
        };
    });

// ============ CORS（开发环境放行前端 Vite 端口） ============
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ============ 启动即建表 + 种子数据（SQLite / MySQL 通用） ============
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);
        logger.LogInformation("数据库已就绪：{Provider}", provider);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "数据库初始化失败，请检查 appsettings.json 的 Database 配置");
    }
}

// ============ 中间件管道 ============
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// 写操作审计（放在授权之后，确保能拿到已解析的用户声明）
app.UseMiddleware<AuditMiddleware>();

app.MapControllers();

// 健康检查（部署探活用）
app.MapGet("/api/health", () => Results.Ok(new { status = "ok", provider, time = DateTime.Now }));

app.Run();
