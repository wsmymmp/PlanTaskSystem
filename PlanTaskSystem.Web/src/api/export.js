import request from './request'

const download = (url, params, filename) =>
  request.get(url, { params, responseType: 'blob' }).then((blob) => {
    const link = document.createElement('a')
    link.href = URL.createObjectURL(new Blob([blob]))
    link.download = `${filename}-${new Date().toISOString().slice(0, 10)}.xlsx`
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(link.href)
  })

export function exportTasks(projectId) {
  return download('/export/tasks', { projectId }, '任务报表')
}

export function exportWorklogs(projectId) {
  return download('/export/worklogs', { projectId }, '工时报表')
}

export function exportRisks(projectId) {
  return download('/export/risks', { projectId }, '风险台账')
}

export function exportProjects() {
  return download('/export/projects', {}, '项目汇总')
}
