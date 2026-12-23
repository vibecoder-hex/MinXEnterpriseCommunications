import type { LoginDto } from '@/domain/models/login-dto'

import { apiClient } from '../api-client'

export async function authenticate({ username, password }: LoginDto) {
    const { data } = await apiClient.post<{ token?: unknown }>('/Authentication', {
        username,
        password,
    })
    return data?.token
}
