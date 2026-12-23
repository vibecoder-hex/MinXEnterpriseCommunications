import type { ChatDto, GroupChatDto, PrivateChatDto } from '@/domain/models/chat-dto'

import { apiClient } from '../api-client'

export async function getChats(token: string | null, signal: AbortSignal) {
    const { data } = await apiClient.get<ChatDto[]>('/Chats', {
        headers: { Authorization: `Bearer ${token}` },
        signal,
    })
    return data
}

export async function deleteChat(chatUuid: string, token: string | null, signal: AbortSignal) {
    await apiClient.delete(`/Chats/${chatUuid}`, {
        headers: { Authorization: `Bearer ${token}` },
        signal,
    })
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

export async function getGroupChats(token: string | null, signal: AbortSignal) {
    const { data } = await apiClient.get<GroupChatDto[]>('/Chats/Groups', {
        headers: { Authorization: `Bearer ${token}` },
        signal,
    })
    return data
}

export async function createGroupChat(
    name: string,
    userUuids: string[],
    token: string | null,
    signal: AbortSignal,
) {
    const { data } = await apiClient.post<{ chatUuid: string }>(
        '/Chats/Groups',
        { name, userUuids },
        {
            headers: { Authorization: `Bearer ${token}` },
            signal,
        },
    )
    return data
}
