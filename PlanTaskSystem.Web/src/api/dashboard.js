import request from './request'

// 首页统计看板
export function getStat() {
  return request.get('/dashboard/stat')
}

// 周日历日程块
export function getWeekSchedule(start, end) {
  return request.get('/dashboard/weekSchedule', { params: { start, end } })
}

// 今日任务清单
export function getTodayTask() {
  return request.get('/dashboard/today')
}

// 最近调整记录（分页）
export function getChangeLog(params) {
  return request.get('/dashboard/log', { params })
}
