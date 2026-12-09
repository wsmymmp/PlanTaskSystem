import request from './request'

export function getProjectPage(params) {
  return request.get('/project/page', { params })
}

export function saveProject(data) {
  return request.post('/project/save', data)
}

export function deleteProject(id) {
  return request.delete(`/project/${id}`)
}
