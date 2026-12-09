import request from './request'

// 汇总大屏看板数据
export function getBoardSummary() {
  return request.get('/stat/board')
}
