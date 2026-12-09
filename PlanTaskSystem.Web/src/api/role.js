import request from './request'

export function getRoleList() {
  return request.get('/role/list')
}

export function getMenuCatalog() {
  return request.get('/role/menus/catalog')
}

export function getMyMenus() {
  return request.get('/role/menus/my')
}

export function saveRole(data) {
  return request.post('/role/save', data)
}

export function deleteRole(id) {
  return request.delete(`/role/${id}`)
}
