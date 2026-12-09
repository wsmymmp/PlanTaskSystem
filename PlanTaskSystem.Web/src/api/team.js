import request from './request'

export function getTeamPage(params) {
  return request.get('/team/page', { params })
}

export function saveTeam(data) {
  return request.post('/team/save', data)
}

export function deleteTeam(id) {
  return request.delete(`/team/${id}`)
}

export function addMember(teamId, userId, role) {
  return request.post('/team/member/add', null, { params: { teamId, userId, role } })
}

export function removeMember(teamId, userId) {
  return request.delete('/team/member', { params: { teamId, userId } })
}

export function getMemberList(teamId) {
  return request.get('/team/member/list', { params: { teamId } })
}
