import request from './request'

export function getAuditPage(params) {
  return request.get('/audit/page', { params })
}
