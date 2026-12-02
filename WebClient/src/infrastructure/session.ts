import type { LoginDto } from '@/domain/models/login-dto'
import { apiClient } from './api-client'

// sessionStorage сохраняет токен при перезагрузке в той же вкладке.
const tokenKey = 'minx.token'

export function getToken() {
  return sessionStorage.getItem(tokenKey)
}

export async function startSession({ username, password }: LoginDto) {
  const { data } = await apiClient.post<{ token: string }>('/Authentication', {
    username,
    password,
  })

  if (typeof data?.token !== 'string' || !data.token) return false

  sessionStorage.setItem(tokenKey, data.token)
  return true
}

export function endSession() {
  sessionStorage.removeItem(tokenKey)
}
