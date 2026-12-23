import { onMounted, onUnmounted, ref, type Ref } from 'vue'

import type { MessageDto } from '@/domain/models/message-dto'
import { createChatClient } from '@/infrastructure/signalr/signalr-client'

import type { Chat } from './chat-state'

export class ChatConnection {
    readonly connectionError = ref('')
    private readonly chatClient
    private retry: number | undefined
    private retryDelay = 3000

    constructor(
        private readonly selectedChat: Ref<Chat | undefined>,
        receiveMessage: (chatUuid: string, message: MessageDto) => void,
        private readonly refreshChats: () => void,
        private readonly signal: AbortSignal,
    ) {
        this.chatClient = createChatClient(receiveMessage, this.reconnect.bind(this))
        onMounted(this.connect.bind(this))
        onUnmounted(this.disconnect.bind(this))
    }

    private disconnect() {
        window.clearTimeout(this.retry)
        void this.chatClient.disconnect().catch(() => undefined)
    }

    private async connect() {
        try {
            await this.chatClient.connect()
            this.connectionError.value = ''
            this.retryDelay = 3000
        } catch {
            if (this.signal.aborted) return
            this.reconnect()
        }
        if (!this.signal.aborted) this.refreshChats()
    }

    private reconnect() {
        if (this.signal.aborted) return
        this.connectionError.value = 'Нет связи с чатом. Пробуем подключиться снова…'
        window.clearTimeout(this.retry)
        this.retry = window.setTimeout(this.connect.bind(this), this.retryDelay)
        this.retryDelay = Math.min(this.retryDelay * 2, 30000)
    }

    async sendMessage(text: string) {
        const chat = this.selectedChat.value
        if (!chat || chat.isSubmitting || chat.isDeleting) return

        const draft = chat.draft
        chat.error = ''
        chat.isSubmitting = true

        try {
            if (chat.type === 'private') {
                await this.chatClient.sendMessageToUser(chat.recipientUsername, text)
            } else {
                await this.chatClient.sendMessageToGroup(chat.id, text)
            }
            this.connectionError.value = ''
            // Не стираем черновик, если пользователь изменил его за время отправки.
            if (chat.draft === draft) chat.draft = ''
        } catch {
            chat.error = 'Не удалось отправить сообщение. Попробуйте ещё раз.'
        } finally {
            chat.isSubmitting = false
        }
    }
}
