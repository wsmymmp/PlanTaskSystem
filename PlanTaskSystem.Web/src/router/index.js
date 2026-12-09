import { createRouter, createWebHistory } from 'vue-router'
import { ElMessage } from 'element-plus'
import { getToken, getRole, hasRole } from '@/utils/auth'

// meta.roles 为空表示所有登录用户可见；meta.code 对应角色菜单权限码（见后端 MenuCodes）
// 权限码只影响左侧菜单显示，接口侧仍由后端做角色校验
const routes = [
  {
    path: '/login',
    name: 'Login',
    component: () => import('@/views/login/Login.vue'),
    meta: { public: true }
  },
  {
    path: '/',
    component: () => import('@/layout/MainLayout.vue'),
    redirect: '/dashboard',
    children: [
      {
        path: 'dashboard',
        name: 'Workbench',
        component: () => import('@/views/dashboard/Workbench.vue'),
        meta: { title: '工作台', icon: 'Odometer', code: 'dashboard' }
      },
      {
        path: 'bigScreen',
        name: 'BigScreen',
        component: () => import('@/views/dashboard/BigScreen.vue'),
        meta: { title: '汇总大屏', icon: 'DataLine', roles: ['admin', 'manager'], code: 'bigScreen' }
      },
      {
        path: 'project',
        name: 'ProjectList',
        component: () => import('@/views/project/ProjectList.vue'),
        meta: { title: '项目管理', icon: 'Folder', code: 'project' }
      },
      {
        path: 'change',
        name: 'ChangeList',
        component: () => import('@/views/project/ChangeList.vue'),
        meta: { title: '变更管理', icon: 'EditPen', code: 'change' }
      },
      {
        path: 'task',
        name: 'TaskList',
        component: () => import('@/views/task/TaskList.vue'),
        meta: { title: '任务日程', icon: 'Calendar', code: 'task' }
      },
      {
        path: 'taskBoard',
        name: 'TaskBoard',
        component: () => import('@/views/task/TaskBoard.vue'),
        meta: { title: '任务看板', icon: 'List', code: 'taskBoard' }
      },
      {
        path: 'gantt',
        name: 'GanttChart',
        component: () => import('@/views/task/GanttChart.vue'),
        meta: { title: '甘特图', icon: 'TrendCharts', code: 'gantt' }
      },
      {
        path: 'milestone',
        name: 'MilestoneList',
        component: () => import('@/views/milestone/MilestoneList.vue'),
        meta: { title: '里程碑', icon: 'Flag', code: 'milestone' }
      },
      {
        path: 'worklog',
        name: 'WorklogList',
        component: () => import('@/views/worklog/WorklogList.vue'),
        meta: { title: '工时填报', icon: 'Clock', code: 'worklog' }
      },
      {
        path: 'worklogAudit',
        name: 'WorklogAudit',
        component: () => import('@/views/worklog/WorklogAudit.vue'),
        meta: { title: '工时审批', icon: 'Checked', roles: ['admin', 'manager'], code: 'worklogAudit' }
      },
      {
        path: 'risk',
        name: 'RiskList',
        component: () => import('@/views/risk/RiskList.vue'),
        meta: { title: '风险台账', icon: 'Warning', code: 'risk' }
      },
      {
        path: 'document',
        name: 'DocumentList',
        component: () => import('@/views/document/DocumentList.vue'),
        meta: { title: '文档库', icon: 'Document', code: 'document' }
      },
      {
        path: 'batch',
        name: 'BatchList',
        component: () => import('@/views/batch/BatchList.vue'),
        meta: { title: '批次管理', icon: 'Box', code: 'batch' }
      },
      {
        path: 'budget',
        name: 'BudgetList',
        component: () => import('@/views/budget/BudgetList.vue'),
        meta: { title: '项目预算', icon: 'Money', code: 'budget' }
      },
      {
        path: 'team',
        name: 'TeamList',
        component: () => import('@/views/team/TeamList.vue'),
        meta: { title: '团队管理', icon: 'UserFilled', code: 'team' }
      },
      {
        path: 'user',
        name: 'UserList',
        component: () => import('@/views/user/UserList.vue'),
        meta: { title: '人员管理', icon: 'Avatar', roles: ['admin'], code: 'user' }
      },
      {
        path: 'role',
        name: 'RoleList',
        component: () => import('@/views/system/RoleList.vue'),
        meta: { title: '角色权限', icon: 'Key', roles: ['admin'], code: 'role' }
      },
      {
        path: 'tag',
        name: 'TagList',
        component: () => import('@/views/tag/TagList.vue'),
        meta: { title: '标签管理', icon: 'PriceTag', roles: ['admin'], code: 'tag' }
      },
      {
        path: 'audit',
        name: 'AuditLog',
        component: () => import('@/views/system/AuditLog.vue'),
        meta: { title: '操作审计', icon: 'Memo', roles: ['admin'], code: 'audit' }
      },
      {
        path: 'export',
        name: 'ExportPage',
        component: () => import('@/views/export/ExportPage.vue'),
        meta: { title: '报表导出', icon: 'Download', roles: ['admin', 'manager'], code: 'export' }
      },
      {
        path: 'notification',
        name: 'NotificationList',
        component: () => import('@/views/notification/NotificationList.vue'),
        meta: { title: '我的通知', icon: 'Bell', code: 'notification' }
      }
    ]
  },
  // 兜底：未知路由回首页
  { path: '/:pathMatch(.*)*', redirect: '/dashboard' }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

router.beforeEach((to, from, next) => {
  const token = getToken()

  if (!to.meta.public && !token) {
    next('/login')
    return
  }

  if (to.path === '/login' && token) {
    next('/dashboard')
    return
  }

  // 角色守卫：无权访问时提示并留在上一页（直接输 URL 则回工作台）
  const roles = to.meta.roles
  if (roles && roles.length > 0 && token && !hasRole(...roles)) {
    ElMessage.warning(`当前角色（${getRole() || '未知'}）无权访问「${to.meta.title || to.path}」`)
    next(from.path && from.path !== to.path ? false : '/dashboard')
    return
  }

  next()
})

export default router
