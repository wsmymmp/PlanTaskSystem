import request from './request'

// 账号密码登录，返回 { token, userId, userName, realName, roleCode, roleName }
export function login(data) {
  return request.post('/auth/login', data)
}

// 当前登录用户信息（含角色）
export function getProfile() {
  return request.get('/auth/profile')
}
