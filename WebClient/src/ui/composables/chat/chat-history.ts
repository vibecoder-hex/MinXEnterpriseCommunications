import type { ChatMessage } from '@/domain/models/chat'
import { getMessages } from '@/infrastructure/http/requests/message-requests'
import { getToken } from '@/infrastructure/session'

import { compareMessages, toMessage, updatePreview } from './chat-messages'
import type { Chat } from './chat-state'

export class ChatHistory {
    constructor(
        private readonly signal: AbortSignal,
        private readonly sessionExpired: (error: unknown) => boolean,
    ) {}

    async loadHistory(chat: Chat, older = false) {
        if (chat.isLoading) {
            if (!older) chat.refreshPending = true
            return
        }

        chat.isLoading = true
        chat.historyError = ''
        // После разрыва связи между последней страницей и загруженной историей может быть пропуск.
        const anchor = older ? undefined : (chat.historyAnchor ?? chat.messages[0]?.messageUuid)
        let before = older ? chat.messages[0]?.messageUuid : undefined
        try {
            const loaded = new Map<string, ChatMessage>()
            let hasMore = false
            do {
                const page = await getMessages(chat.id, before, getToken(), this.signal)
                if (this.signal.aborted) return
                for (const message of page.messages) {
                    loaded.set(message.messageUuid, toMessage(message, chat.recipientUsername))
                }
                hasMore = page.hasMore
                before = page.messages[0]?.messageUuid
            } while (anchor && !loaded.has(anchor) && hasMore && before)

            if (older || !chat.historyAnchor || !hasMore) chat.hasMore = hasMore
            for (const message of chat.messages) loaded.set(message.messageUuid, message)
            chat.messages = [...loaded.values()].sort(compareMessages)
            const latest = chat.messages.at(-1)
            if (!older && latest) {
                chat.historyAnchor = latest.messageUuid
                updatePreview(chat, latest)
            }
        } catch (error) {
            if (this.signal.aborted || this.sessionExpired(error)) return
            chat.retryOlder = older
            chat.historyError = 'Не удалось загрузить сообщения.'
        } finally {
            chat.isLoading = false
            if (chat.refreshPending && !this.signal.aborted) {
                chat.refreshPending = false
                void this.loadHistory(chat)
            }
        }
    }
}
