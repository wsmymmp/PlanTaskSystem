import request from './request'

export function getNotificationList(unreadOnly = false) {
  return request.get('/notification/list', { params: { unreadOnly } })
}

export function getUnreadCount() {
  return request.get('/notification/unreadCount')
}

export function readNotification(id) {
  return request.post(`/notification/read/${id}`)
}

export function readAllNotifications() {
  return request.post('/notification/readAll')
}
