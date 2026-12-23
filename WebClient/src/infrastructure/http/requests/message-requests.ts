import type { MessagePageDto } from '@/domain/models/message-dto'

import { apiClient } from '../api-client'

export async function getMessages(
    chatUuid: string,
    before: string | undefined,
    token: string | null,
    signal: AbortSignal,
) {
    const { data } = await apiClient.get<MessagePageDto>(`/Chats/${chatUuid}/Messages`, {
        params: { before },
        headers: { Authorization: `Bearer ${token}` },
        signal,
    })
    return data
}
