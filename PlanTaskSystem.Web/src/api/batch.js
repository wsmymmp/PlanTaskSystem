import request from './request'

export function saveBatch(data) {
  return request.post('/batch/save', data)
}

export function deleteBatch(id) {
  return request.delete(`/batch/${id}`)
}

export function getBatchPage(params) {
  return request.get('/batch/page', { params })
}
