import request from './request'

// 新增 / 编辑任务（含时间冲突检测与变更日志）
export function saveTask(data) {
  return request.post('/task/save', data)
}

// 看板任务列表（可按项目筛选）
export function getTaskBoard(projectId) {
  return request.get('/task/board', { params: { projectId } })
}

// 拖拽变更任务状态
export function updateTaskStatus(data) {
  return request.post('/task/updateStatus', data)
}
