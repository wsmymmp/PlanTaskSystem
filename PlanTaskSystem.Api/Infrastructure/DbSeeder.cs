using BC = BCrypt.Net.BCrypt;
using Microsoft.EntityFrameworkCore;
using PlanTaskSystem.Api.Core.Entities;
using PlanTaskSystem.Api.Core.Enums;

namespace PlanTaskSystem.Api.Infrastructure;

/// <summary>
/// 首次启动种子数据：账号、角色、团队、项目、里程碑、任务链、工时、风险、批次、预算、文档版本、通知
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        var now = DateTime.Now;
        var today = now.Date;

        // ---------- 1. 账号 ----------
        if (!await db.SysUsers.AnyAsync())
        {
            db.SysUsers.AddRange(
                new SysUser
                {
                    UserName = "admin", RealName = "系统管理员", RoleCode = RoleCodes.Admin,
                    Password = BC.HashPassword("admin123"), Status = 1, DeptName = "信息中心", HourlyRate = 180,
                    CreateTime = now, UpdateTime = now
                },
                new SysUser
                {
                    UserName = "manager", RealName = "张经理", RoleCode = RoleCodes.Manager,
                    Password = BC.HashPassword("manager123"), Status = 1, DeptName = "项目管理部", HourlyRate = 160,
                    CreateTime = now, UpdateTime = now
                },
                new SysUser
                {
                    UserName = "member", RealName = "李开发", RoleCode = RoleCodes.Member,
                    Password = BC.HashPassword("member123"), Status = 1, DeptName = "研发中心", HourlyRate = 120,
                    CreateTime = now, UpdateTime = now
                });
            await db.SaveChangesAsync();
        }

        var adminId = await GetUserIdAsync(db, "admin");
        var managerId = await GetUserIdAsync(db, "manager");
        var memberId = await GetUserIdAsync(db, "member");

        // ---------- 2. 角色与菜单权限 ----------
        if (!await db.Roles.AnyAsync())
        {
            db.Roles.AddRange(
                new Role
                {
                    Code = RoleCodes.Admin, Name = "系统管理员", Description = "拥有全部菜单与管理权限",
                    Permissions = string.Join(",", MenuCodes.AdminPermissions), Sort = 1, IsBuiltin = 1
                },
                new Role
                {
                    Code = RoleCodes.Manager, Name = "项目经理", Description = "项目 / 任务 / 工时审批 / 风险 / 预算",
                    Permissions = string.Join(",", MenuCodes.ManagerPermissions), Sort = 2, IsBuiltin = 1
                },
                new Role
                {
                    Code = RoleCodes.Member, Name = "普通成员", Description = "查看项目、维护自己的任务与工时",
                    Permissions = string.Join(",", MenuCodes.MemberPermissions), Sort = 3, IsBuiltin = 1
                });
            await db.SaveChangesAsync();
        }

        // ---------- 3. 标签 ----------
        if (!await db.Tags.AnyAsync())
        {
            db.Tags.AddRange(
                new Tag { TagName = "需求", Color = "#409EFF", TagType = "phase" },
                new Tag { TagName = "开发", Color = "#67C23A", TagType = "phase" },
                new Tag { TagName = "测试", Color = "#E6A23C", TagType = "phase" },
                new Tag { TagName = "紧急", Color = "#F56C6C", TagType = "level" },
                new Tag { TagName = "评审", Color = "#909399", TagType = "phase" });
            await db.SaveChangesAsync();
        }

        // ---------- 4. 团队 ----------
        if (!await db.Teams.AnyAsync())
        {
            var team = new Team
            {
                TeamName = "研发一组", TeamDesc = "负责核心业务系统研发", CreateUserId = adminId,
                CreateTime = now, UpdateTime = now
            };
            db.Teams.Add(team);
            await db.SaveChangesAsync();

            db.TeamUsers.AddRange(
                new TeamUser { TeamId = team.Id, UserId = memberId, Role = 0 },
                new TeamUser { TeamId = team.Id, UserId = managerId, Role = 1 });
            await db.SaveChangesAsync();
        }

        // ---------- 5. 项目 ----------
        if (!await db.Projects.AnyAsync())
        {
            db.Projects.AddRange(
                new Project
                {
                    ProjectName = "企业 ERP 升级改造", ProjectCode = "ERP-2026",
                    ProjectDesc = "财务、采购、生产模块一体化升级", OwnerUserId = managerId,
                    StartDate = today.AddDays(-10), EndDate = today.AddDays(60),
                    Status = ProjectStatusEnum.Running, Progress = 35, CreateTime = now, UpdateTime = now
                },
                new Project
                {
                    ProjectName = "MES 车间看板", ProjectCode = "MES-2026",
                    ProjectDesc = "车间实时产量与设备状态可视化", OwnerUserId = managerId,
                    StartDate = today.AddDays(20), EndDate = today.AddDays(90),
                    Status = ProjectStatusEnum.NotStart, Progress = 0, CreateTime = now, UpdateTime = now
                });
            await db.SaveChangesAsync();
        }

        var projectId = await db.Projects.OrderBy(p => p.Id).Select(p => p.Id).FirstAsync();

        // ---------- 6. 里程碑 ----------
        if (!await db.Milestones.AnyAsync())
        {
            db.Milestones.AddRange(
                new Milestone
                {
                    ProjectId = projectId, Name = "需求确认完成", PlanDate = today.AddDays(-3),
                    ActualDate = today.AddDays(-4), Status = 2, OwnerUserId = managerId, Remark = "需求规格说明书已评审"
                },
                new Milestone
                {
                    ProjectId = projectId, Name = "核心功能开发完成", PlanDate = today.AddDays(15),
                    Status = 1, OwnerUserId = memberId, Remark = "含采购、库存、生产模块"
                },
                new Milestone
                {
                    ProjectId = projectId, Name = "上线验收", PlanDate = today.AddDays(45),
                    Status = 0, OwnerUserId = managerId, Remark = "客户现场验收"
                });
            await db.SaveChangesAsync();
        }

        var milestoneIds = await db.Milestones.Where(m => m.ProjectId == projectId)
            .OrderBy(m => m.PlanDate).Select(m => m.Id).ToListAsync();

        // ---------- 7. 任务（含前置关系，供甘特图与关键路径演示） ----------
        if (!await db.Tasks.AnyAsync())
        {
            var t1 = new TaskEntity
            {
                TaskTitle = "需求调研与原型确认", ProjectId = projectId, UserId = managerId,
                StartTime = today.AddDays(-10).AddHours(9), EndTime = today.AddDays(-7).AddHours(18),
                Status = TaskStatusEnum.Finished, Priority = 2, Progress = 100, IsTimeConflict = 0,
                MilestoneId = milestoneIds.ElementAtOrDefault(0), EstimateHours = 16, TagIds = "1",
                SortOrder = 1, CreateTime = now, UpdateTime = now
            };
            var t2 = new TaskEntity
            {
                TaskTitle = "接口开发与联调", ProjectId = projectId, UserId = memberId,
                StartTime = today.AddDays(-5).AddHours(9), EndTime = today.AddDays(4).AddHours(18),
                Status = TaskStatusEnum.Running, Priority = 3, Progress = 50, IsTimeConflict = 0,
                MilestoneId = milestoneIds.ElementAtOrDefault(1), EstimateHours = 80, TagIds = "2",
                SortOrder = 2, CreateTime = now, UpdateTime = now
            };
            var t3 = new TaskEntity
            {
                TaskTitle = "集成测试与缺陷修复", ProjectId = projectId, UserId = memberId,
                StartTime = today.AddDays(5).AddHours(9), EndTime = today.AddDays(12).AddHours(18),
                Status = TaskStatusEnum.WaitStart, Priority = 2, Progress = 0, IsTimeConflict = 0,
                MilestoneId = milestoneIds.ElementAtOrDefault(1), EstimateHours = 48, TagIds = "3",
                SortOrder = 3, CreateTime = now, UpdateTime = now
            };
            var t4 = new TaskEntity
            {
                TaskTitle = "上线部署与验收", ProjectId = projectId, UserId = managerId,
                StartTime = today.AddDays(13).AddHours(9), EndTime = today.AddDays(20).AddHours(18),
                Status = TaskStatusEnum.WaitStart, Priority = 3, Progress = 0, IsTimeConflict = 0,
                MilestoneId = milestoneIds.ElementAtOrDefault(2), EstimateHours = 40, TagIds = "5",
                SortOrder = 4, CreateTime = now, UpdateTime = now
            };
            var t5 = new TaskEntity
            {
                TaskTitle = "项目周会与进度汇报", ProjectId = projectId, UserId = managerId,
                StartTime = today.AddHours(14), EndTime = today.AddHours(16),
                Status = TaskStatusEnum.WaitStart, Priority = 1, Progress = 0, IsTimeConflict = 0,
                EstimateHours = 2, TagIds = "5", SortOrder = 5, CreateTime = now, UpdateTime = now
            };

            db.Tasks.AddRange(t1, t2, t3, t4, t5);
            await db.SaveChangesAsync();

            // 依赖链：需求 → 开发 → 测试 → 上线
            t2.PredecessorIds = t1.Id.ToString();
            t3.PredecessorIds = t2.Id.ToString();
            t4.PredecessorIds = t3.Id.ToString();
            await db.SaveChangesAsync();
        }

        // ---------- 8. 工时 ----------
        if (!await db.Worklogs.AnyAsync())
        {
            var firstTaskId = await db.Tasks.OrderBy(t => t.Id).Select(t => t.Id).FirstAsync();
            var secondTaskId = await db.Tasks.OrderBy(t => t.Id).Skip(1).Select(t => t.Id).FirstOrDefaultAsync();

            db.Worklogs.AddRange(
                new Worklog
                {
                    TaskId = firstTaskId, ProjectId = projectId, UserId = managerId,
                    WorkDate = today.AddDays(-6), Hours = 8, Content = "需求评审与原型确认会议",
                    Status = 1, AuditUserId = adminId, AuditRemark = "确认通过", AuditTime = now.AddDays(-5)
                },
                new Worklog
                {
                    TaskId = firstTaskId, ProjectId = projectId, UserId = memberId,
                    WorkDate = today.AddDays(-5), Hours = 6, Content = "接口清单梳理与文档编写",
                    Status = 1, AuditUserId = managerId, AuditRemark = "通过", AuditTime = now.AddDays(-4)
                },
                new Worklog
                {
                    TaskId = secondTaskId, ProjectId = projectId, UserId = memberId,
                    WorkDate = today.AddDays(-1), Hours = 7.5, Content = "采购模块接口开发",
                    Status = 1, AuditUserId = managerId, AuditRemark = "通过", AuditTime = now
                },
                new Worklog
                {
                    TaskId = secondTaskId, ProjectId = projectId, UserId = memberId,
                    WorkDate = today, Hours = 4, Content = "库存模块联调（待审批）", Status = 0
                });
            await db.SaveChangesAsync();
        }

        // ---------- 9. 风险 ----------
        if (!await db.Risks.AnyAsync())
        {
            db.Risks.AddRange(
                new Risk
                {
                    ProjectId = projectId, Title = "客户需求变更频繁导致工期顺延", Category = "进度",
                    Probability = 4, Impact = 4, Level = 16, OwnerUserId = managerId, Status = 1,
                    Mitigation = "建立变更单流程，变更必须评估工期与成本"
                },
                new Risk
                {
                    ProjectId = projectId, Title = "第三方支付接口联调延迟", Category = "技术",
                    Probability = 3, Impact = 3, Level = 9, OwnerUserId = memberId, Status = 1,
                    Mitigation = "提前申请测试环境，准备 Mock 服务兜底"
                },
                new Risk
                {
                    ProjectId = projectId, Title = "关键开发人员请假", Category = "资源",
                    Probability = 2, Impact = 4, Level = 8, OwnerUserId = managerId, Status = 2,
                    Mitigation = "已安排备份人员接手", CloseDate = today.AddDays(-2)
                });
            await db.SaveChangesAsync();
        }

        // ---------- 10. 批次 ----------
        if (!await db.Batches.AnyAsync())
        {
            db.Batches.AddRange(
                new Batch
                {
                    BatchNo = "ERP-B20261101", ProjectId = projectId, PlanQty = 100, DoneQty = 65,
                    StartDate = today.AddDays(-8), EndDate = today.AddDays(10), Status = 1, Remark = "第一阶段交付批次"
                },
                new Batch
                {
                    BatchNo = "ERP-B20261201", ProjectId = projectId, PlanQty = 50, DoneQty = 0,
                    StartDate = today.AddDays(20), EndDate = today.AddDays(40), Status = 0, Remark = "第二阶段交付批次"
                });
            await db.SaveChangesAsync();
        }

        // ---------- 11. 预算（人力科目的实际额按已通过工时自动汇总） ----------
        if (!await db.BudgetItems.AnyAsync())
        {
            var rates = await db.SysUsers.ToDictionaryAsync(u => u.Id, u => u.HourlyRate);
            var approved = await db.Worklogs.Where(w => w.ProjectId == projectId && w.Status == 1).ToListAsync();
            var labor = Math.Round(approved.Sum(w => w.Hours * rates.GetValueOrDefault(w.UserId, 0)), 2);

            db.BudgetItems.AddRange(
                new BudgetItem
                {
                    ProjectId = projectId, Category = "人力", BudgetAmount = 120000, ActualAmount = labor,
                    Remark = "按已审批工时自动累计"
                },
                new BudgetItem
                {
                    ProjectId = projectId, Category = "采购", BudgetAmount = 60000, ActualAmount = 18500,
                    Remark = "服务器与测试设备采购"
                },
                new BudgetItem
                {
                    ProjectId = projectId, Category = "差旅", BudgetAmount = 20000, ActualAmount = 3200,
                    Remark = "客户现场调研"
                });
            await db.SaveChangesAsync();
        }

        // ---------- 12. 文档库（两个真实可下载的历史版本） ----------
        if (!await db.ProjectDocuments.AnyAsync())
        {
            var uploadDir = Path.Combine(AppContext.BaseDirectory, "App_Data", "uploads", projectId.ToString());
            Directory.CreateDirectory(uploadDir);

            var v1Name = $"{Guid.NewGuid():N}.txt";
            var v2Name = $"{Guid.NewGuid():N}.txt";
            var v1Path = Path.Combine(uploadDir, v1Name);
            var v2Path = Path.Combine(uploadDir, v2Name);

            await File.WriteAllTextAsync(v1Path, "ERP 升级改造 · 需求规格说明书 V1\n\n1. 采购模块\n2. 库存模块\n");
            await File.WriteAllTextAsync(v2Path, "ERP 升级改造 · 需求规格说明书 V2\n\n1. 采购模块（含供应商比价）\n2. 库存模块\n3. 生产领料\n");

            db.ProjectDocuments.AddRange(
                new ProjectDocument
                {
                    ProjectId = projectId, DocName = "需求规格说明书", Version = 1,
                    FileName = "需求规格说明书V1.txt", FilePath = Path.Combine(projectId.ToString(), v1Name),
                    FileSize = new FileInfo(v1Path).Length, Remark = "初版，仅含采购与库存",
                    UploadUserId = managerId, IsCurrent = 0, CreateTime = today.AddDays(-9)
                },
                new ProjectDocument
                {
                    ProjectId = projectId, DocName = "需求规格说明书", Version = 2,
                    FileName = "需求规格说明书V2.txt", FilePath = Path.Combine(projectId.ToString(), v2Name),
                    FileSize = new FileInfo(v2Path).Length, Remark = "新增供应商比价与生产领料",
                    UploadUserId = memberId, IsCurrent = 1, CreateTime = today.AddDays(-4)
                });
            await db.SaveChangesAsync();
        }

        // ---------- 13. 通知 ----------
        if (!await db.Notifications.AnyAsync())
        {
            db.Notifications.AddRange(
                new Notification
                {
                    UserId = memberId, Title = "工时待审批",
                    Content = "你有 1 条工时待项目经理审批", Type = "worklog", Link = "/worklog",
                    IsRead = 0, CreateTime = now
                },
                new Notification
                {
                    UserId = managerId, Title = "严重风险预警",
                    Content = "项目「企业 ERP 升级改造」存在严重风险：客户需求变更频繁导致工期顺延",
                    Type = "risk", Link = "/risk", IsRead = 0, CreateTime = now
                });
            await db.SaveChangesAsync();
        }
    }

    private static async Task<long> GetUserIdAsync(AppDbContext db, string userName)
    {
        return (await db.SysUsers.FirstAsync(x => x.UserName == userName)).Id;
    }
}
