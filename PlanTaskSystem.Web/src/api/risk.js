import request from './request'

export function saveRisk(data) {
  return request.post('/risk/save', data)
}

export function deleteRisk(id) {
  return request.delete(`/risk/${id}`)
}

export function getRiskPage(params) {
  return request.get('/risk/page', { params })
}
