const TOKEN_KEY = 'plantask_token'
const USER_KEY = 'plantask_user'

export function getToken() {
  return localStorage.getItem(TOKEN_KEY) || ''
}

export function setToken(token) {
  localStorage.setItem(TOKEN_KEY, token)
}

// 安全读取：localStorage 被手工改坏时不应让整个应用崩在启动阶段
export function getUser() {
  const raw = localStorage.getItem(USER_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw)
  } catch {
    localStorage.removeItem(USER_KEY)
    return null
  }
}

export function setUser(user) {
  localStorage.setItem(USER_KEY, JSON.stringify(user || {}))
}

export function clearAuth() {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
}

// 角色口径：admin 系统管理员 / manager 项目经理 / member 普通成员
export const ROLE_NAMES = {
  admin: '系统管理员',
  manager: '项目经理',
  member: '普通成员'
}

export function getRole() {
  return getUser()?.roleCode || ''
}

export function hasRole(...roles) {
  if (roles.length === 0) return true
  return roles.includes(getRole())
}
