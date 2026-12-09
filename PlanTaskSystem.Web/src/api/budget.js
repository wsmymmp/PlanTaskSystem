import request from './request'

export function saveBudget(data) {
  return request.post('/budget/save', data)
}

export function deleteBudget(id) {
  return request.delete(`/budget/${id}`)
}

export function getBudgetPage(params) {
  return request.get('/budget/page', { params })
}

export function getBudgetSummary(projectId) {
  return request.get('/budget/summary', { params: { projectId } })
}
