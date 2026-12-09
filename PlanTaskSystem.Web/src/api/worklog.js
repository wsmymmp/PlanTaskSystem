import request from './request'

export function saveWorklog(data) {
  return request.post('/worklog/save', data)
}

export function deleteWorklog(id) {
  return request.delete(`/worklog/${id}`)
}

export function auditWorklog(data) {
  return request.post('/worklog/audit', data)
}

export function getWorklogPage(params) {
  return request.get('/worklog/page', { params })
}

export function getWorklogStat(params) {
  return request.get('/worklog/stat', { params })
}
