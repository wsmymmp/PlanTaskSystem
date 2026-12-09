using PlanTaskSystem.Api.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace PlanTaskSystem.Api.Infrastructure;

/// <summary>
/// EF Core 数据库上下文
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<SysUser> SysUsers { get; set; } = null!;
    public DbSet<Team> Teams { get; set; } = null!;
    public DbSet<TeamUser> TeamUsers { get; set; } = null!;
    public DbSet<Project> Projects { get; set; } = null!;
    public DbSet<Tag> Tags { get; set; } = null!;
    public DbSet<TaskEntity> Tasks { get; set; } = null!;
    public DbSet<TaskChangeLog> TaskChangeLogs { get; set; } = null!;
    public DbSet<TaskRemind> TaskReminds { get; set; } = null!;
    public DbSet<ProjectChange> ProjectChanges { get; set; } = null!;

    // ---------- 17 模块新增 ----------
    public DbSet<Milestone> Milestones { get; set; } = null!;
    public DbSet<Worklog> Worklogs { get; set; } = null!;
    public DbSet<Risk> Risks { get; set; } = null!;
    public DbSet<ProjectDocument> ProjectDocuments { get; set; } = null!;
    public DbSet<Batch> Batches { get; set; } = null!;
    public DbSet<BudgetItem> BudgetItems { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<Notification> Notifications { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 团队-成员唯一
        modelBuilder.Entity<TeamUser>()
            .HasIndex(x => new { x.TeamId, x.UserId })
            .IsUnique();

        // 登录账号唯一
        modelBuilder.Entity<SysUser>()
            .HasIndex(x => x.UserName)
            .IsUnique();

        // 高频查询索引：任务按负责人 + 时间、按项目
        modelBuilder.Entity<TaskEntity>()
            .HasIndex(x => new { x.UserId, x.StartTime });

        modelBuilder.Entity<TaskEntity>()
            .HasIndex(x => x.ProjectId);

        modelBuilder.Entity<TaskChangeLog>()
            .HasIndex(x => x.OperateTime);

        modelBuilder.Entity<ProjectChange>()
            .HasIndex(x => new { x.ProjectId, x.Status });

        modelBuilder.Entity<Project>()
            .HasIndex(x => x.ProjectName);

        // ---------- 新增模块索引 ----------
        modelBuilder.Entity<Worklog>()
            .HasIndex(x => new { x.UserId, x.WorkDate });

        modelBuilder.Entity<Worklog>()
            .HasIndex(x => new { x.ProjectId, x.Status });

        modelBuilder.Entity<Risk>()
            .HasIndex(x => new { x.ProjectId, x.Status });

        modelBuilder.Entity<ProjectDocument>()
            .HasIndex(x => new { x.ProjectId, x.DocName, x.Version });

        modelBuilder.Entity<Milestone>()
            .HasIndex(x => new { x.ProjectId, x.PlanDate });

        modelBuilder.Entity<Batch>()
            .HasIndex(x => x.BatchNo)
            .IsUnique();

        modelBuilder.Entity<BudgetItem>()
            .HasIndex(x => new { x.ProjectId, x.Category });

        modelBuilder.Entity<AuditLog>()
            .HasIndex(x => x.CreateTime);

        modelBuilder.Entity<Notification>()
            .HasIndex(x => new { x.UserId, x.IsRead });

        modelBuilder.Entity<Role>()
            .HasIndex(x => x.Code)
            .IsUnique();

        base.OnModelCreating(modelBuilder);
    }
}
