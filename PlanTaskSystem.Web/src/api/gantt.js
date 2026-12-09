import request from './request'

export function getGantt(projectId) {
  return request.get('/gantt', { params: { projectId } })
}
