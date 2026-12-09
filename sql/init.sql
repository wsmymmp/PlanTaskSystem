-- ============================================================
-- 项目工作计划管理系统 · MySQL 8 建库建表脚本（可选）
-- 默认部署用 SQLite，由 EF Core EnsureCreated 自动建表；
-- 仅当把 appsettings.json 的 Database:Provider 改为 MySql 时使用本脚本。
-- 与当前实体定义（17 模块版，含索引与新增列）保持一致。
-- 注意：脚本只建结构，初始账号与演示数据由后端 DbSeeder 写入。
-- ============================================================

CREATE DATABASE IF NOT EXISTS plan_task_db DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;
USE plan_task_db;

-- ---------- 人员 ----------
CREATE TABLE IF NOT EXISTS t_sys_user (
    Id          BIGINT       NOT NULL AUTO_INCREMENT,
    UserName    VARCHAR(50)  NOT NULL COMMENT '登录账号',
    RealName    VARCHAR(50)  NOT NULL COMMENT '姓名',
    Password    VARCHAR(100) NOT NULL COMMENT 'BCrypt 密文',
    RoleCode    VARCHAR(20)  NOT NULL DEFAULT 'member' COMMENT 'admin/manager/member',
    Avatar      VARCHAR(200) NOT NULL DEFAULT '',
    Phone       VARCHAR(20)  NULL,
    Email       VARCHAR(100) NULL,
    DeptName    VARCHAR(50)  NULL COMMENT '所属部门',
    HourlyRate  DOUBLE       NOT NULL DEFAULT 100 COMMENT '时薪(元/小时)，用于人工成本',
    Status      INT          NOT NULL DEFAULT 1 COMMENT '1 启用 0 禁用',
    CreateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    UNIQUE KEY uk_sys_user_name (UserName)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='人员表';

-- ---------- 角色（RBAC 菜单权限） ----------
CREATE TABLE IF NOT EXISTS t_role (
    Id           BIGINT       NOT NULL AUTO_INCREMENT,
    Code         VARCHAR(20)  NOT NULL COMMENT '角色码，与 JWT role 声明一致',
    Name         VARCHAR(50)  NOT NULL,
    Description  VARCHAR(200) NULL,
    Permissions  TEXT         NOT NULL COMMENT '菜单权限码，逗号分隔',
    Sort         INT          NOT NULL DEFAULT 0,
    IsBuiltin    INT          NOT NULL DEFAULT 0 COMMENT '1 内置角色不可删',
    UpdateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    UNIQUE KEY uk_role_code (Code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='角色表';

-- ---------- 团队 ----------
CREATE TABLE IF NOT EXISTS t_team (
    Id           BIGINT       NOT NULL AUTO_INCREMENT,
    TeamName     VARCHAR(50)  NOT NULL,
    TeamDesc     VARCHAR(255) NULL,
    CreateUserId BIGINT       NOT NULL,
    CreateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='团队表';

CREATE TABLE IF NOT EXISTS t_team_user (
    Id     BIGINT NOT NULL AUTO_INCREMENT,
    TeamId BIGINT NOT NULL,
    UserId BIGINT NOT NULL,
    Role   INT    NOT NULL DEFAULT 0 COMMENT '0 成员 1 负责人',
    PRIMARY KEY (Id),
    KEY idx_team_user_team (TeamId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='团队成员表';

-- ---------- 项目 ----------
CREATE TABLE IF NOT EXISTS t_project (
    Id          BIGINT       NOT NULL AUTO_INCREMENT,
    ProjectName VARCHAR(100) NOT NULL,
    ProjectCode VARCHAR(50)  NULL,
    ProjectDesc VARCHAR(500) NULL,
    OwnerUserId BIGINT       NOT NULL COMMENT '项目负责人',
    TeamId      BIGINT       NULL,
    StartDate   DATETIME     NULL,
    EndDate     DATETIME     NULL,
    Status      INT          NOT NULL DEFAULT 0 COMMENT '0 未开始 1 进行中 2 已完成 3 暂停',
    Progress    INT          NOT NULL DEFAULT 0,
    CreateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_project_name (ProjectName),
    KEY idx_project_code (ProjectCode)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='项目表';

-- ---------- 里程碑 ----------
CREATE TABLE IF NOT EXISTS t_milestone (
    Id          BIGINT       NOT NULL AUTO_INCREMENT,
    ProjectId   BIGINT       NOT NULL,
    Name        VARCHAR(100) NOT NULL,
    PlanDate    DATETIME     NOT NULL,
    ActualDate  DATETIME     NULL,
    Status      INT          NOT NULL DEFAULT 0 COMMENT '0 未开始 1 进行中 2 已完成 3 延期',
    OwnerUserId BIGINT       NOT NULL,
    Remark      VARCHAR(500) NULL,
    CreateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_milestone_project_plan (ProjectId, PlanDate)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='里程碑表';

-- ---------- 任务 ----------
CREATE TABLE IF NOT EXISTS t_task (
    Id             BIGINT       NOT NULL AUTO_INCREMENT,
    TaskTitle      VARCHAR(200) NOT NULL,
    ProjectId      BIGINT       NULL,
    UserId         BIGINT       NOT NULL COMMENT '负责人',
    TagIds         VARCHAR(100) NOT NULL DEFAULT '' COMMENT '标签 ID 逗号分隔',
    StartTime      DATETIME     NULL,
    EndTime        DATETIME     NULL,
    Status         INT          NOT NULL DEFAULT 0 COMMENT '0 待开始 1 进行中 2 已完成 3 逾期',
    Priority       INT          NOT NULL DEFAULT 1 COMMENT '1 低 2 中 3 高',
    Progress       INT          NOT NULL DEFAULT 0,
    Remark         VARCHAR(500) NULL,
    IsTimeConflict INT          NOT NULL DEFAULT 0 COMMENT '0 正常 1 时间冲突',
    MilestoneId    BIGINT       NULL COMMENT '关联里程碑',
    PredecessorIds VARCHAR(200) NOT NULL DEFAULT '' COMMENT '前置任务 ID 逗号分隔，用于甘特依赖连线',
    EstimateHours  DOUBLE       NOT NULL DEFAULT 0 COMMENT '预估工时(小时)',
    SortOrder      INT          NOT NULL DEFAULT 0 COMMENT '同项目内展示排序',
    CreateTime     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_task_user_start (UserId, StartTime),
    KEY idx_task_project (ProjectId),
    KEY idx_task_milestone (MilestoneId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='任务表';

-- ---------- 标签 ----------
CREATE TABLE IF NOT EXISTS t_tag (
    Id      BIGINT      NOT NULL AUTO_INCREMENT,
    TagName VARCHAR(50) NOT NULL,
    Color   VARCHAR(20) NOT NULL DEFAULT '#409EFF',
    TagType VARCHAR(50) NULL COMMENT '分类，如 phase / level',
    PRIMARY KEY (Id),
    UNIQUE KEY uk_tag_name (TagName)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='标签表';

-- ---------- 项目变更单 ----------
CREATE TABLE IF NOT EXISTS t_project_change (
    Id            BIGINT       NOT NULL AUTO_INCREMENT,
    ProjectId     BIGINT       NOT NULL,
    ChangeTitle   VARCHAR(200) NOT NULL,
    ChangeType    VARCHAR(50)  NOT NULL COMMENT '范围/进度/资源/成本/其他',
    Reason        TEXT         NOT NULL,
    Proposal      TEXT         NOT NULL,
    Impact        TEXT         NOT NULL,
    ApplyUserId   BIGINT       NOT NULL,
    ApplyUserName VARCHAR(50)  NOT NULL,
    Status        INT          NOT NULL DEFAULT 0 COMMENT '0 待审批 1 已通过 2 已驳回 3 已撤销',
    AuditRemark   VARCHAR(500) NOT NULL DEFAULT '',
    AuditUserId   BIGINT       NULL,
    CreateTime    DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    AuditTime     DATETIME     NULL,
    PRIMARY KEY (Id),
    KEY idx_change_project_status (ProjectId, Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='项目变更单';

-- ---------- 任务调整记录 ----------
CREATE TABLE IF NOT EXISTS t_task_change_log (
    Id            BIGINT       NOT NULL AUTO_INCREMENT,
    TaskId        BIGINT       NOT NULL,
    TaskName      VARCHAR(200) NOT NULL,
    ChangeContent VARCHAR(500) NOT NULL,
    OldValue      VARCHAR(500) NULL,
    NewValue      VARCHAR(500) NULL,
    ChangeReason  VARCHAR(500) NULL,
    OperateUserId BIGINT       NOT NULL,
    OperateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_log_time (OperateTime)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='任务调整记录';

-- ---------- 任务提醒 ----------
CREATE TABLE IF NOT EXISTS t_task_remind (
    Id         BIGINT   NOT NULL AUTO_INCREMENT,
    TaskId     BIGINT   NOT NULL,
    RemindTime DATETIME NOT NULL,
    RemindType INT      NOT NULL DEFAULT 0 COMMENT '0 站内 1 邮件',
    IsSend     INT      NOT NULL DEFAULT 0,
    PRIMARY KEY (Id),
    KEY idx_remind_task (TaskId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='任务提醒表';

-- ---------- 工时 ----------
CREATE TABLE IF NOT EXISTS t_worklog (
    Id          BIGINT       NOT NULL AUTO_INCREMENT,
    TaskId      BIGINT       NULL,
    ProjectId   BIGINT       NULL,
    UserId      BIGINT       NOT NULL COMMENT '填报人',
    WorkDate    DATETIME     NOT NULL,
    Hours       DOUBLE       NOT NULL COMMENT '工时(小时)',
    Content     VARCHAR(500) NOT NULL,
    Status      INT          NOT NULL DEFAULT 0 COMMENT '0 待审批 1 已通过 2 已驳回',
    AuditUserId BIGINT       NULL,
    AuditRemark VARCHAR(500) NULL,
    AuditTime   DATETIME     NULL,
    CreateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_worklog_user_date (UserId, WorkDate),
    KEY idx_worklog_project_status (ProjectId, Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='工时表';

-- ---------- 风险台账 ----------
CREATE TABLE IF NOT EXISTS t_risk (
    Id          BIGINT       NOT NULL AUTO_INCREMENT,
    ProjectId   BIGINT       NOT NULL,
    Title       VARCHAR(200) NOT NULL,
    Category    VARCHAR(50)  NOT NULL DEFAULT '进度',
    Probability INT          NOT NULL DEFAULT 3 COMMENT '发生概率 1~5',
    Impact      INT          NOT NULL DEFAULT 3 COMMENT '影响程度 1~5',
    Level       INT          NOT NULL DEFAULT 9 COMMENT '概率×影响，16 及以上为严重',
    OwnerUserId BIGINT       NOT NULL,
    Status      INT          NOT NULL DEFAULT 0 COMMENT '0 已识别 1 应对中 2 已关闭',
    Mitigation  VARCHAR(500) NULL,
    CloseDate   DATETIME     NULL,
    CreateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_risk_project_status (ProjectId, Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='风险台账';

-- ---------- 文档库（多版本） ----------
CREATE TABLE IF NOT EXISTS t_project_document (
    Id           BIGINT       NOT NULL AUTO_INCREMENT,
    ProjectId    BIGINT       NOT NULL,
    DocName      VARCHAR(100) NOT NULL COMMENT '逻辑文档名，多版本共用',
    Version      INT          NOT NULL DEFAULT 1,
    FileName     VARCHAR(200) NOT NULL COMMENT '原始文件名',
    FilePath     VARCHAR(300) NOT NULL COMMENT 'App_Data/uploads 下的相对路径',
    FileSize     BIGINT       NOT NULL DEFAULT 0,
    Remark       VARCHAR(500) NULL,
    UploadUserId BIGINT       NOT NULL,
    IsCurrent    INT          NOT NULL DEFAULT 1 COMMENT '1 当前版本',
    CreateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_doc_project_name_version (ProjectId, DocName, Version)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='项目文档版本表';

-- ---------- 批次 ----------
CREATE TABLE IF NOT EXISTS t_batch (
    Id        BIGINT       NOT NULL AUTO_INCREMENT,
    BatchNo   VARCHAR(50)  NOT NULL,
    ProjectId BIGINT       NOT NULL,
    TaskId    BIGINT       NULL,
    PlanQty   INT          NOT NULL DEFAULT 0,
    DoneQty   INT          NOT NULL DEFAULT 0,
    StartDate DATETIME     NULL,
    EndDate   DATETIME     NULL,
    Status    INT          NOT NULL DEFAULT 0 COMMENT '0 待生产 1 生产中 2 已完成 3 已暂停',
    Remark    VARCHAR(500) NULL,
    CreateTime DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    UNIQUE KEY uk_batch_no (BatchNo),
    KEY idx_batch_project (ProjectId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='批次表';

-- ---------- 预算科目 ----------
CREATE TABLE IF NOT EXISTS t_budget_item (
    Id           BIGINT       NOT NULL AUTO_INCREMENT,
    ProjectId    BIGINT       NOT NULL,
    Category     VARCHAR(50)  NOT NULL COMMENT '人力/采购/差旅/外包/其他',
    BudgetAmount DOUBLE       NOT NULL DEFAULT 0,
    ActualAmount DOUBLE       NOT NULL DEFAULT 0 COMMENT '人力科目按已审批工时自动累计',
    Remark       VARCHAR(500) NULL,
    CreateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_budget_project_category (ProjectId, Category)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='项目预算科目表';

-- ---------- 操作审计 ----------
CREATE TABLE IF NOT EXISTS t_audit_log (
    Id           BIGINT       NOT NULL AUTO_INCREMENT,
    Module       VARCHAR(50)  NOT NULL,
    Action       VARCHAR(200) NOT NULL COMMENT '请求方法 + 路径',
    OperatorId   BIGINT       NOT NULL,
    OperatorName VARCHAR(50)  NOT NULL,
    RoleCode     VARCHAR(20)  NULL,
    StatusCode   INT          NOT NULL DEFAULT 200,
    Detail       VARCHAR(300) NULL,
    Ip           VARCHAR(50)  NULL,
    CreateTime   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_audit_time (CreateTime)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='操作审计表';

-- ---------- 站内通知 ----------
CREATE TABLE IF NOT EXISTS t_notification (
    Id         BIGINT       NOT NULL AUTO_INCREMENT,
    UserId     BIGINT       NOT NULL,
    Title      VARCHAR(100) NOT NULL,
    Content    VARCHAR(500) NOT NULL,
    Type       VARCHAR(20)  NOT NULL DEFAULT 'system' COMMENT 'worklog/risk/change/system',
    IsRead     INT          NOT NULL DEFAULT 0,
    Link       VARCHAR(200) NULL,
    CreateTime DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Id),
    KEY idx_notify_user_read (UserId, IsRead)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='站内通知表';

-- 说明：初始账号（admin / manager / member）与演示数据由后端启动时的 DbSeeder 写入，
-- 密码统一用 BCrypt 加密，因此脚本里不再插入明文密码。
