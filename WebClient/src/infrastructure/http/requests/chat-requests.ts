import type { ChatDto, PrivateChatDto } from '@/domain/models/chat-dto'

import { apiClient } from '../api-client'

export async function getChats(token: string | null, signal: AbortSignal) {
  const { data } = await apiClient.get<ChatDto[]>('/Chats', {
    headers: { Authorization: `Bearer ${token}` },
    signal,
  })
  return data
}

export async function openPrivateChat(username: string, token: string | null, signal: AbortSignal) {
  const { data } = await apiClient.post<PrivateChatDto>(
    '/Chats/Private',
    { username },
    {
      headers: { Authorization: `Bearer ${token}` },
      signal,
    },
  )
  return data
}
