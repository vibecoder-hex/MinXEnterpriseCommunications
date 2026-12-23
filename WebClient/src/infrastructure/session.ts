import type { LoginDto } from '@/domain/models/login-dto'
import { authenticate } from './http/requests/authentication-requests'

// sessionStorage сохраняет токен при перезагрузке в той же вкладке.
const tokenKey = 'minx.token'

export function getToken() {
    return sessionStorage.getItem(tokenKey)
}

export async function startSession(credentials: LoginDto) {
    const token = await authenticate(credentials)

    if (typeof token !== 'string' || !token) return false

    sessionStorage.setItem(tokenKey, token)
    return true
}

export function endSession() {
    sessionStorage.removeItem(tokenKey)
}
