import type { GroupChatDto } from '@/domain/models/chat-dto'
import { createGroupChat as requestGroupChat } from '@/infrastructure/http/requests/chat-requests'
import { getToken } from '@/infrastructure/session'

import { toMessage, updatePreview } from './chat-messages'
import { createChatState, type Chat } from './chat-state'

function createGroupChat(dto: GroupChatDto) {
    return {
        ...createChatState(dto.chatUuid, dto.name || 'Групповой чат', dto.creationTime),
        type: 'group' as const,
        recipientUsername: '' as const,
        members: dto.members,
    }
}

export function readGroupChat(dto: GroupChatDto, existing: Chat | undefined) {
    const chat = existing?.type === 'group' ? existing : createGroupChat(dto)
    chat.members = dto.members
    if (dto.lastMessage) updatePreview(chat, toMessage(dto.lastMessage, ''))
    return chat
}

export class GroupChat {
    constructor(private readonly showChat: (chatUuid: string) => Promise<void>) {}

    async createGroupChat(name: string, userUuids: string[], signal: AbortSignal) {
        const group = await requestGroupChat(name, userUuids, getToken(), signal)
        if (signal.aborted) return
        await this.showChat(group.chatUuid)
    }
}
