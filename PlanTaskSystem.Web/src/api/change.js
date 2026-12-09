import request from './request'

// 变更单分页列表
export function getChangePage(params) {
  return request.get('/projectChange/page', { params })
}

// 新增 / 编辑变更单
export function saveChange(data) {
  return request.post('/projectChange/save', data)
}

// 删除变更单
export function deleteChange(id) {
  return request.delete(`/projectChange/${id}`)
}

// 审批：通过 / 驳回
export function auditChange(data) {
  return request.post('/projectChange/audit', data)
}

// 申请人撤销变更单
export function cancelChange(id) {
  return request.post(`/projectChange/cancel/${id}`)
}
