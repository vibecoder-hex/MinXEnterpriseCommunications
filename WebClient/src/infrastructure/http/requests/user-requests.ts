import type { AddUserDto } from '@/domain/models/add-user-dto'
import type { UserProfileDto } from '@/domain/models/user-profile-dto'

import { apiClient } from '../api-client'
import { HttpStatusCode } from '../http-status'

export async function registerUser(user: AddUserDto) {
  const { status } = await apiClient.post('/User', user)
  return status === HttpStatusCode.Created
}

export async function getProfile(token: string | null, signal: AbortSignal) {
  const { data } = await apiClient.get<UserProfileDto>('/User/Profile', {
    headers: { Authorization: `Bearer ${token}` },
    signal,
  })
  return data
}
