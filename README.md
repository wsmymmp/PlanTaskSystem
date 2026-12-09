# 项目工作计划管理系统（PlanTaskSystem）

面向企业内部项目交付的计划管理平台，覆盖「项目 → 里程碑 → 任务日程 / 甘特图 → 工时填报与审批 → 风险 / 预算 / 批次 / 文档 → 汇总看板与 Excel 报表」的完整闭环。

- 后端：.NET 10 / ASP.NET Core Web API + EF Core 9 + JWT + BCrypt
- 前端：Vue 3.5 + Vue Router 4 + Element Plus 2.8 + ECharts 5 + Axios + Day.js（Vite 5 构建）
- 数据库：**SQLite（默认，零配置直接跑）**，可切换 MySQL 8

> 本目录是 **17 模块新版**（不是四模块加固版）。默认 SQLite 库由 EF Core `EnsureCreated` 自动建表，启动即带演示数据。

---

## 一、功能模块（21 个菜单）

| 分组 | 菜单 | 说明 |
| --- | --- | --- |
| 工作台 | 工作台 | 我的任务、本周日程、今日任务、操作动态 |
| | 汇总大屏 | 项目进度、任务状态、工时、风险等聚合看板 |
| 项目 | 项目管理 | 项目建档、负责人、进度、状态 |
| | 变更管理 | 变更单申请 / 审批 / 驳回 / 撤销 |
| 计划 | 任务日程 | 任务建档，含时间冲突检测、调整留痕 |
| | 任务看板 | 按状态列拖拽流转 |
| | 甘特图 | SVG 时间轴 + 依赖箭头 + **关键路径**高亮 |
| | 里程碑 | 阶段节点、逾期标记、关联任务完成度 |
| 工时 | 工时填报 | 按任务 / 日期填报，0.5~24h，不可填未来 |
| | 工时审批 | 通过 / 驳回，驳回必须写意见 |
| 管控 | 风险台账 | 概率×影响自动评级，严重风险自动通知 |
| | 文档库 | 同名文档版本自动递增、当前版本标记、下载/删除 |
| | 批次管理 | 批次号唯一、计划/完成数量、完成率 |
| | 项目预算 | 人力/采购/差旅/外包/其他，人力实际额按已审批工时回写 |
| 组织 | 团队管理 | 团队与成员（负责人/成员） |
| | 人员管理 | 账号 CRUD、部门、时薪（admin） |
| | 角色权限 | RBAC：菜单权限码勾选，内置角色不可删（admin） |
| | 标签管理 | 标签颜色与分类（admin） |
| 系统 | 操作审计 | 写操作自动留痕：人、动作、结果码、IP（admin） |
| | 报表导出 | 任务 / 工时 / 风险 / 项目汇总 4 张 xlsx（admin,manager） |
| | 我的通知 | 工时审批、严重风险等站内消息，未读角标轮询 |

### RBAC 口径
- 角色码：`admin`（系统管理员）/ `manager`（项目经理）/ `member`（普通成员），与 JWT 的 `role` 声明一致。
- 菜单权限码共 21 个，存于 `t_role.Permissions`（逗号分隔）；前端左侧菜单按 `/api/role/menus/my` 返回的权限码过滤，接口侧同时做角色校验（越权返回 403）。
- 内置角色不可删除、不可改 `Code`；自定义角色可直接新建并分配给账号。

---

## 二、目录结构

```
PlanTaskSystem/
├─ PlanTaskSystem.sln
├─ README.md
├─ 审核报告.md                          # 本轮审核与验证结论
├─ scripts/smoke-test.ps1               # 37 项接口冒烟测试
├─ sql/init.sql                         # MySQL 8 建表脚本（可选）
├─ PlanTaskSystem.Api/                  # 后端
│  ├─ Program.cs                        # DI、建表+种子、中间件管道
│  ├─ appsettings.json                  # Database / Redis / JWT
│  ├─ Core/
│  │  ├─ Entities/                      # 20 个实体（含 Worklog/Risk/ProjectDocument/Milestone/Batch/BudgetItem/Role/AuditLog/Notification）
│  │  ├─ Dtos/                          # 入参出参、ApiResult、PageQuery、甘特/工时/风险/文档等 DTO
│  │  ├─ Enums/                         # RoleCodes / MenuCodes / 各类状态枚举
│  │  ├─ Options/                       # JwtOptions / RedisOptions
│  │  └─ Serialization/                 # FlexibleDateTimeConverter（兼容 "yyyy-MM-dd HH:mm:ss"）
│  ├─ Controllers/                      # 20 个控制器
│  ├─ Services/                         # 业务实现 + Interfaces
│  ├─ Infrastructure/                   # AppDbContext / DbSeeder / SimpleXlsx / RedisService
│  ├─ Middleware/                       # GlobalExceptionMiddleware / AuditMiddleware
│  └─ App_Data/uploads/{projectId}/      # 运行期上传的文档（随库自动创建）
└─ PlanTaskSystem.Web/                  # 前端
   ├─ vite.config.js                    # dev 端口 5173，代理 /api → 5000
   └─ src/
      ├─ api/                           # 21 个接口封装（含 export/document blob 下载）
      ├─ views/                         # 21 个页面
      ├─ router/index.js                # 路由 + meta.roles / meta.code
      ├─ layout/MainLayout.vue          # 菜单、通知角标轮询
      └─ utils/                        # auth.js 角色、menus.js 权限码缓存
```

---

## 三、快速开始

### 1. 后端（默认 SQLite）

```powershell
cd PlanTaskSystem.Api
dotnet restore
dotnet run
```

- 默认地址 `http://localhost:5000`；开发环境 Swagger：`http://localhost:5000/swagger`
- 首次启动会在 `PlanTaskSystem.Api` 下生成 `plantask.db` 并写入演示数据
- **想重置数据**：停掉进程，删除 `plantask.db`、`plantask.db-shm`、`plantask.db-wal`，重启即可

### 2. 前端

```powershell
cd PlanTaskSystem.Web
npm install
npm run dev      # http://localhost:5173，/api 已代理到 5000
npm run build    # 产物在 dist/
```

### 3. 一键冒烟测试

```powershell
# 后端已在运行（推荐使用全新库）
pwsh ./scripts/smoke-test.ps1

# 或让脚本自动拉起后端（会先删除 Api 目录下的 plantask.db*）
pwsh ./scripts/smoke-test.ps1 -StartApi
```

当前版本实测：**37 项全部通过**（详见 `审核报告.md`）。

### 4. 演示账号

| 账号 | 密码 | 角色 | 时薪 |
| --- | --- | --- | --- |
| admin | admin123 | 系统管理员 | 180 元/时 |
| manager | manager123 | 项目经理（张经理） | 160 元/时 |
| member | member123 | 普通成员（李开发） | 120 元/时 |

---

## 四、数据库配置

`PlanTaskSystem.Api/appsettings.json`：

```jsonc
"Database": {
  "Provider": "Sqlite",                       // Sqlite | MySql
  "SqliteConnection": "Data Source=plantask.db",
  "MySqlConnection": "server=localhost;port=3306;database=plan_task_db;user=root;password=***;charset=utf8mb4"
}
```

- 切 MySQL：把 `Provider` 改为 `MySql`，执行 `sql/init.sql` 建库建表（或依赖 `EnsureCreated` 自动建表），再启动后端。
- 注意：MySQL 版本的 `MySqlServerVersion` 已固定为 `8.0.21`，不使用 `AutoDetect`（无库时会直接崩）。
- Redis 默认关闭（`Redis.Enabled=false`）；开启后用于缓存与分布式锁，不影响主流程。

> 金额与工时字段统一使用 `double`：SQLite provider 不支持对 `decimal` 做 `SUM`/排序，会抛 "SQLite cannot apply aggregate operator 'Sum'"。

---

## 五、接口清单（前缀 `/api`，统一返回 `{success,msg,data}`；分页 `{total,list}`）

| 模块 | 接口 |
| --- | --- |
| 认证 | `POST /auth/login`、`GET /auth/profile` |
| 人员 | `GET /user/page`、`POST /user/save`（admin）、`DELETE /user/{id}`（admin） |
| 项目 | `GET /project/page`、`POST /project/save`、`DELETE /project/{id}` |
| 任务 | `POST /task/save`、`POST /task/updateStatus`、`GET /task/board?projectId` |
| 甘特 | `GET /gantt?projectId`（返回任务、依赖、关键路径、时间范围） |
| 里程碑 | `POST /milestone/save`、`DELETE /milestone/{id}`、`GET /milestone/page` |
| 工时 | `POST /worklog/save`、`DELETE /worklog/{id}`、`POST /worklog/audit`（admin,manager）、`GET /worklog/page`、`GET /worklog/stat` |
| 风险 | `POST /risk/save`（admin,manager）、`DELETE /risk/{id}`、`GET /risk/page` |
| 文档 | `POST /document/upload`（multipart）、`GET /document/page?currentOnly`、`GET /document/download/{id}`、`DELETE /document/{id}` |
| 批次 | `POST /batch/save`、`DELETE /batch/{id}`、`GET /batch/page` |
| 预算 | `POST /budget/save`、`DELETE /budget/{id}`、`GET /budget/page`、`GET /budget/summary?projectId` |
| 角色 | `GET /role/list`、`GET /role/menus/catalog`、`GET /role/menus/my`、`POST /role/save`、`DELETE /role/{id}` |
| 审计 | `GET /audit/page?module&operatorId&start&end`（admin） |
| 通知 | `GET /notification/list?unreadOnly`、`GET /notification/unreadCount`、`POST /notification/read/{id}`、`POST /notification/readAll` |
| 导出 | `GET /export/tasks|worklogs|risks|projects`（xlsx 流，admin,manager） |
| 其他 | `GET /dashboard/stat`、`/dashboard/weekSchedule`、`/dashboard/today`、`/dashboard/log`、`GET /stat/board`、`GET /team/...`、`GET /tag/list`、`/projectChange/...`、`GET /health` |

### 业务规则要点
- **甘特图**：Kahn 拓扑排序 + 最长工期链回溯计算关键路径；存在环时环上任务降级、不参与传递；工期下限 0.5 天。
- **工时**：0 < 小时 ≤ 24；不可填未来日期；只能改自己未审批的记录；驳回必须填意见；审批通过后按「已通过工时 × 各人时薪」重算项目「人力」科目实际额，并发送站内通知。
- **风险**：`Level = 概率 × 影响`，≤4 低 / 5~9 中 / 10~15 高 / ≥16 严重；严重且未关闭时通知 admin 与 manager。
- **文档**：扩展名白名单（doc/docx/xls/xlsx/ppt/pptx/pdf/txt/zip/png/jpg 等），单文件 ≤ 50MB；同名文档版本号 `max+1`，旧版自动置 `IsCurrent=0`；落盘 `App_Data/uploads/{projectId}/{GUID}.ext`，下载前做路径穿越校验。
- **预算**：「人力」科目不可删除，实际额只能由工时回写；同项目同科目唯一。
- **审计**：`AuditMiddleware` 只记录 `/api/` 下的 POST/PUT/PATCH/DELETE，跳过 `/api/auth`，不记录请求体；写日志失败只告警，不影响业务。
- **导出**：使用内置 `SimpleXlsx` 生成标准 OOXML（inlineStr + 数字单元格），不依赖第三方 Excel 库。

---

## 六、常见问题

| 现象 | 处理 |
| --- | --- |
| 启动报实体/表不匹配 | 旧 `plantask.db` 与新版结构不一致：删除 `plantask.db*` 后重启（`EnsureCreated` 不做迁移） |
| `dotnet` 不在 PATH | 用 `C:\Program Files\dotnet\dotnet.exe` 全路径，或把 dotnet 目录加入 PATH |
| 前端 `npm install` 报 `EBADSIZE` | 换 registry 或复用已有 `node_modules`；本项目已在 `registry.npmjs.org` 与 npmmirror 均出现过，属网络/缓存问题，可 `npm cache clean --force` 后重试 |
| `vite build` 报 `Unexpected "\x88"` | 本机 esbuild postinstall 被拦，`vite.config.js` 已设 `esbuild: false` + `minify: 'terser'`，需保证 terser 已安装 |
| 端口占用 | 后端改 `--urls http://127.0.0.1:5001`，前端改 `VITE_API_TARGET` |
| 403 | 当前角色无权：检查路由 `meta.roles` 与后端 `[Authorize(Roles=...)]`，以及角色菜单权限码 |

---

## 七、版本说明

- **v2.0（本目录）**：17 模块完整版，21 个菜单、20 个控制器、21 个页面；后端 0 警告 0 错误，接口冒烟 37/37 通过，前端 `vite build` 通过。
- v1.x：四模块加固版（项目 / 任务 / 变更 / 团队人员标签），保留在旧目录，不在本包内。
