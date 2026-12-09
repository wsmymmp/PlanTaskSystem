import request from './request'

export function uploadDocument(formData) {
  return request.post('/document/upload', formData, {
    headers: { 'Content-Type': 'multipart/form-data' }
  })
}

export function getDocumentPage(params) {
  return request.get('/document/page', { params })
}

export function deleteDocument(id) {
  return request.delete(`/document/${id}`)
}

// 返回 Blob，供页面触发浏览器下载
export function downloadDocument(id) {
  return request.get(`/document/download/${id}`, { responseType: 'blob' })
}
