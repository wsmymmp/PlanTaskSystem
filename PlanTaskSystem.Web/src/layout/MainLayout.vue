<template>
  <el-container class="layout">
    <!-- 桌面端侧边菜单 -->
    <el-aside v-if="!isMobile" :width="collapsed ? '64px' : 'var(--sidebar-width)'" class="aside">
      <div class="logo">
        <el-icon :size="22"><Briefcase /></el-icon>
        <span v-if="!collapsed" class="logo-text">计划管理系统</span>
      </div>
      <el-menu
        :default-active="route.path"
        :collapse="collapsed"
        router
        class="menu"
        background-color="#1f2d3d"
        text-color="#c0ccda"
        active-text-color="#409eff"
      >
        <el-menu-item v-for="item in menuItems" :key="item.path" :index="item.path">
          <el-icon><component :is="item.meta.icon" /></el-icon>
          <template #title>{{ item.meta.title }}</template>
        </el-menu-item>
      </el-menu>
    </el-aside>

    <el-container>
      <!-- 顶栏 -->
      <el-header class="header">
        <div class="header-left">
          <!-- 移动端汉堡按钮 -->
          <el-icon class="collapse-btn hidden-mobile" @click="drawerVisible = true">
            <Menu />
          </el-icon>
          <!-- 桌面端折叠按钮 -->
          <el-icon v-if="!isMobile" class="collapse-btn" @click="collapsed = !collapsed">
            <Fold v-if="!collapsed" />
            <Expand v-else />
          </el-icon>
          <el-breadcrumb separator="/">
            <el-breadcrumb-item>{{ route.meta.title }}</el-breadcrumb-item>
          </el-breadcrumb>
        </div>
        <div class="header-right">
          <el-badge :value="unread" :hidden="unread === 0" class="notice-bell" @click="router.push('/notification')">
            <el-icon :size="18" class="bell-icon"><Bell /></el-icon>
          </el-badge>
          <el-tag size="small" :type="roleTagType" class="role-tag">{{ roleName }}</el-tag>
          <el-dropdown @command="onCommand">
            <div class="user">
              <el-avatar :size="30">{{ avatarText }}</el-avatar>
              <span class="user-name hidden-desktop">{{ user?.realName || '未登录' }}</span>
              <el-icon><ArrowDown /></el-icon>
            </div>
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item disabled>{{ user?.userName }}</el-dropdown-item>
                <el-dropdown-item command="logout" divided>退出登录</el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </div>
      </el-header>

      <!-- 内容区 -->
      <el-main class="main">
        <router-view />
      </el-main>
    </el-container>

    <!-- 移动端抽屉菜单 -->
    <el-drawer
      v-model="drawerVisible"
      :with-header="false"
      :show-close="false"
      direction="ltr"
      size="240px"
      class="menu-drawer"
    >
      <div class="logo">
        <el-icon :size="22"><Briefcase /></el-icon>
        <span class="logo-text">计划管理系统</span>
      </div>
      <el-menu
        :default-active="route.path"
        router
        class="menu"
        background-color="#1f2d3d"
        text-color="#c0ccda"
        active-text-color="#409eff"
      >
        <el-menu-item v-for="item in menuItems" :key="item.path" :index="item.path">
          <el-icon><component :is="item.meta.icon" /></el-icon>
          <template #title>{{ item.meta.title }}</template>
        </el-menu-item>
      </el-menu>
    </el-drawer>
  </el-container>
</template>

<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import {
  Fold,
  Expand,
  ArrowDown,
  Briefcase,
  Bell,
  Menu
} from '@element-plus/icons-vue'
import { getUser, clearAuth, hasRole, ROLE_NAMES } from '@/utils/auth'
import { clearMenus, getCachedMenus, loadMenus } from '@/utils/menus'
import { getUnreadCount } from '@/api/notification'

const route = useRoute()
const router = useRouter()
const collapsed = ref(false)
const user = ref(getUser())
const unread = ref(0)
let unreadTimer = null

// 角色信息
const roleCode = computed(() => user.value?.roleCode || '')
const roleName = computed(() => user.value?.roleName || ROLE_NAMES[roleCode.value] || '未知角色')
const roleTagType = computed(() => ({ admin: 'danger', manager: 'warning', member: 'info' }[roleCode.value] || 'info'))

// 移动端判断（≤767px）
const mql = window.matchMedia('(max-width: 767px)')
const isMobile = ref(mql.matches)
const drawerVisible = ref(false)

const onMqlChange = () => {
  isMobile.value = mql.matches
  if (!isMobile.value) drawerVisible.value = false
}

// 菜单按角色 + 角色菜单权限码双重过滤（权限码由后端角色配置下发）
const menuCodes = ref(getCachedMenus())
const menuItems = computed(() => {
  const children = router.getRoutes().find((r) => r.path === '/')?.children || []
  return children.filter((item) => {
    const roles = item.meta?.roles
    if (roles && roles.length > 0 && !hasRole(...roles)) return false
    const code = item.meta?.code
    if (code && menuCodes.value && menuCodes.value.length && !menuCodes.value.includes(code)) return false
    return true
  })
})

const avatarText = computed(() => (user.value?.realName || 'U').slice(0, 1))

function onCommand(command) {
  if (command === 'logout') {
    clearAuth()
    clearMenus()
    router.push('/login')
  }
}

async function refreshUnread() {
  try {
    const res = await getUnreadCount()
    unread.value = res?.count ?? res ?? 0
  } catch {
    // 未读角标失败不影响主流程
  }
}

async function refreshMenus() {
  try {
    menuCodes.value = await loadMenus()
  } catch {
    // 拉取权限失败时退化为角色过滤
  }
}

// 路由切换后关闭移动端抽屉
watch(() => route.path, () => {
  drawerVisible.value = false
})

onMounted(() => {
  mql.addEventListener('change', onMqlChange)
  refreshMenus()
  refreshUnread()
  unreadTimer = setInterval(refreshUnread, 60000)
})

onBeforeUnmount(() => {
  mql.removeEventListener('change', onMqlChange)
  if (unreadTimer) clearInterval(unreadTimer)
})
</script>

<style scoped>
.layout {
  height: 100%;
}

.aside {
  background: #1f2d3d;
  transition: width 0.2s;
  overflow: hidden;
}

.logo {
  height: var(--header-height);
  display: flex;
  align-items: center;
  gap: 8px;
  color: #fff;
  padding: 0 18px;
  white-space: nowrap;
}

.logo-text {
  font-weight: 600;
}

.menu {
  border-right: none;
}

.header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  background: #fff;
  border-bottom: 1px solid var(--border);
}

.header-left {
  display: flex;
  align-items: center;
  gap: 14px;
}

.collapse-btn {
  cursor: pointer;
  font-size: 18px;
}

.header-right {
  display: flex;
  align-items: center;
  gap: 16px;
}

.role-tag {
  font-weight: 500;
}

.notice-bell {
  cursor: pointer;
  display: inline-flex;
  align-items: center;
}

.bell-icon {
  color: #606266;
}

.user {
  display: flex;
  align-items: center;
  gap: 8px;
  cursor: pointer;
}

.user-name {
  font-size: 14px;
}

.main {
  background: var(--bg-page);
  padding: 16px;
}

/* 移动端抽屉深色背景 */
:deep(.menu-drawer) {
  background: #1f2d3d;
}

:deep(.menu-drawer .el-drawer__body) {
  background: #1f2d3d;
  padding: 0;
}

@media (max-width: 767px) {
  .main {
    padding: 10px;
  }

  .role-tag {
    display: none;
  }
}
</style>
