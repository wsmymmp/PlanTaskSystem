import { getMyMenus } from '@/api/role'

const MENU_KEY = 'plantask_menus'

// 角色菜单权限码缓存：登录后由布局层拉取，刷新页面时先读缓存避免菜单闪烁
export function getCachedMenus() {
  const raw = localStorage.getItem(MENU_KEY)
  if (!raw) return null
  try {
    const list = JSON.parse(raw)
    return Array.isArray(list) ? list : null
  } catch {
    localStorage.removeItem(MENU_KEY)
    return null
  }
}

export function setCachedMenus(list) {
  localStorage.setItem(MENU_KEY, JSON.stringify(list || []))
}

export async function loadMenus() {
  const res = await getMyMenus()
  const menus = res?.menus || []
  setCachedMenus(menus)
  return menus
}

export function clearMenus() {
  localStorage.removeItem(MENU_KEY)
}
