import request from './request'

export function getUserPage(params) {
  return request.get('/user/page', { params })
}

export function saveUser(data) {
  return request.post('/user/save', data)
}

export function deleteUser(id) {
  return request.delete(`/user/${id}`)
}
