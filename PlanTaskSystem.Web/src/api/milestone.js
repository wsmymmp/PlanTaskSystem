import request from './request'

export function saveMilestone(data) {
  return request.post('/milestone/save', data)
}

export function deleteMilestone(id) {
  return request.delete(`/milestone/${id}`)
}

export function getMilestonePage(params) {
  return request.get('/milestone/page', { params })
}
