import { onUnmounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'

import type { ChatDto } from '@/domain/models/chat-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { openPrivateChat as requestPrivateChat } from '@/infrastructure/http/requests/chat-requests'
import { getToken } from '@/infrastructure/session'

import { toMessage, updatePreview } from './chat-messages'
import { createChatState, type Chat } from './chat-state'

function createPrivateChat(dto: ChatDto) {
    return {
        ...createChatState(dto.chatUuid, dto.recipientUsername, dto.creationTime),
        type: 'private' as const,
        recipientUsername: dto.recipientUsername,
        members: undefined,
    }
}

export function readPrivateChat(dto: ChatDto, existing: Chat | undefined) {
    const chat = existing?.type === 'private' ? existing : createPrivateChat(dto)
    if (dto.lastMessage) updatePreview(chat, toMessage(dto.lastMessage, dto.recipientUsername))
    return chat
}

export class PrivateChat {
    readonly opening = ref(false)
    readonly chatError = ref('')
    private openRequest: AbortController | undefined

    constructor(
        private readonly showChat: (chatUuid: string) => Promise<void>,
        private readonly sessionExpired: (error: unknown) => boolean,
    ) {
        const route = useRoute()

        watch(
            () => route.fullPath,
            () => {
                this.openRequest?.abort()
                this.opening.value = false
                this.chatError.value = ''
            },
        )

        onUnmounted(() => this.openRequest?.abort())
    }

    async openPrivateChat(username: string) {
        if (this.opening.value) return
        this.openRequest = new AbortController()
        const { signal } = this.openRequest
        this.opening.value = true
        this.chatError.value = ''
        try {
            const chat = await requestPrivateChat(username, getToken(), signal)
            if (signal.aborted) return
            await this.showChat(chat.chatUuid)
        } catch (error) {
            if (signal.aborted || this.sessionExpired(error)) return
            this.chatError.value =
                error instanceof HttpError && error.status === HttpStatusCode.BadRequest
                    ? 'Нельзя открыть чат с самим собой.'
                    : 'Не удалось открыть чат. Попробуйте ещё раз.'
        } finally {
            if (!signal.aborted) this.opening.value = false
        }
    }
}
