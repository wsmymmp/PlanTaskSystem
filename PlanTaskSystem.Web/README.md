# 项目工作计划管理系统 - 前端（PlanTaskSystem.Web）

Vue3 + Vite + Element Plus + Vue Router + Axios 实现，对接后端 `PlanTaskSystem.Api`。

## 技术栈

| 类别 | 技术 |
| ---- | ---- |
| 框架 | Vue 3（Composition API，`<script setup>`） |
| 构建 | Vite 5 |
| UI | Element Plus 2.x + 官方图标 |
| 路由 | Vue Router 4（含登录守卫） |
| 请求 | Axios（JWT 注入、统一解包、401 跳转） |
| 图表 | ECharts 5（汇总大屏） |
| 日期 | dayjs（含 isoWeek 本周计算） |
| 响应式 | 断点 767px，移动端抽屉菜单 + 栅格降级 + 横滚 |

## 目录结构

```
PlanTaskSystem.Web/
├─ index.html
├─ package.json
├─ vite.config.js              # /api 代理到后端 5000 端口
├─ public/favicon.svg
└─ src/
   ├─ main.js                  # 入口：注册 ElementPlus / 图标 / 路由
   ├─ App.vue
   ├─ router/index.js          # 路由表 + 登录守卫
   ├─ utils/auth.js            # token / 用户信息本地存储
   ├─ api/                     # 各模块接口封装
   │  ├─ request.js
   │  ├─ auth.js  dashboard.js  project.js  task.js
   │  ├─ team.js  user.js  tag.js  change.js  stat.js
   ├─ layout/MainLayout.vue    # 侧边菜单 + 顶栏 + 内容区
   ├─ styles/global.css
   └─ views/
      ├─ login/Login.vue
      ├─ dashboard/Workbench.vue   # 工作台：看板 / 周历 / 时间线 / 提醒 / 标签 / 调整记录
      ├─ dashboard/BigScreen.vue   # 汇总大屏：指标卡 + ECharts 图表
      ├─ project/ProjectList.vue
      ├─ project/ChangeList.vue     # 变更管理：申请 / 审批 / 撤销
      ├─ task/TaskList.vue
      ├─ task/TaskBoard.vue          # 三列拖拽看板：改状态、看进度与冲突
      ├─ team/TeamList.vue
      ├─ user/UserList.vue
      └─ tag/TagList.vue
```

## 页面与功能

- **登录页**：账号密码登录，保存 JWT 与用户信息，路由守卫拦截未登录访问。
- **工作台**：今日待办 / 进行中 / 逾期 / 时间冲突四张统计卡；本周日程周历；今日任务清单；右侧迷你月历、待处理提醒进度条、标签分类、最近调整记录时间线。
- **项目管理**：分页查询、新增 / 编辑弹窗、删除、负责人与团队下拉、周期选择、状态与进度。
- **任务日程**：本周任务视图、状态筛选、新增 / 编辑任务、标签多选、时间段选择、冲突标记。
- **团队管理**：分页、新增 / 编辑 / 删除；成员抽屉（添加 / 移除成员、负责人角色）。
- **人员管理**：分页、新增 / 编辑 / 删除、启用禁用、密码（新增必填、编辑留空不改）。
- **标签管理**：标签卡片、新增 / 编辑 / 删除、颜色选择。
- **变更管理**：按项目 / 状态筛选变更单；新增 / 编辑变更单（类型、原因、方案、影响评估）；审批通过 / 驳回（附意见）；申请人撤销；删除。
- **汇总大屏**：项目总数、进行中、已完成、冲突任务指标卡；任务状态饼图、变更单状态柱状图、近期项目进度条形图，随窗口自适应缩放。
- **移动端适配**：≤767px 时顶栏汉堡按钮唤起抽屉菜单，路由切换自动收起；工作台统计卡 2 列、左右栏堆叠；大屏指标卡逐级降列；周历与表格可横向滚动；弹窗、抽屉窄屏占满宽度。

## 本地运行

```bash
cd PlanTaskSystem.Web
npm install      # 或 pnpm install
npm run dev      # 默认 http://localhost:5173
```

后端需先启动在 `http://localhost:5000`；前端通过 Vite 代理转发 `/api`，无需额外处理跨域。后端地址可在 `.env.development` 的 `VITE_API_TARGET` 调整。

## 生产构建

```bash
npm run build    # 产物输出到 dist/
npm run preview  # 本地预览构建产物
```

## 对接说明

- 后端统一返回结构 `{ success, msg, data }`，Axios 响应拦截器自动解包为 `data`；`success=false` 时弹出 `msg` 提示。
- 请求头自动携带 `Authorization: Bearer <token>`；收到 401 时清除登录态并跳转登录页。
- 任务日程列表复用工作台「本周日程」接口展示；任务看板对接 `GET /api/task/board` 拉取当前用户任务、`POST /api/task/updateStatus` 拖拽变更状态。如需全量任务分页，可在后端补充 `GET /api/task/page` 后在 `api/task.js` 与 `TaskList.vue` 对接。
