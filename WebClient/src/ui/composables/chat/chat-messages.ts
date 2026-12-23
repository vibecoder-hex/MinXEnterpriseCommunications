import type { ChatMessage } from '@/domain/models/chat'
import type { MessageDto } from '@/domain/models/message-dto'

import type { Chat } from './chat-state'

export function toMessage(message: MessageDto, username: string): ChatMessage {
    return {
        messageUuid: message.messageUuid,
        text: message.text,
        // Date отбрасывает доли миллисекунды, по которым PostgreSQL сортирует сообщения.
        microseconds: Number(
            message.sendingTime
                .match(/\.(\d+)/)?.[1]
                ?.padEnd(6, '0')
                .slice(3, 6) ?? 0,
        ),
        sentAt: new Date(message.sendingTime),
        senderName: message.isMine ? undefined : (message.senderUsername ?? username),
    }
}

export function compareMessages(left: ChatMessage, right: ChatMessage) {
    return (
        left.sentAt.getTime() - right.sentAt.getTime() ||
        left.microseconds - right.microseconds ||
        left.messageUuid.localeCompare(right.messageUuid)
    )
}

export function updatePreview(chat: Chat, message: ChatMessage) {
    if (!chat.lastMessage || compareMessages(message, chat.lastMessage) > 0) {
        chat.lastMessage = message
    }
}

export function addMessage(chat: Chat, dto: MessageDto, selectedChat: Chat | undefined) {
    if (chat.messages.some((message) => message.messageUuid === dto.messageUuid)) return

    const message = toMessage(dto, chat.recipientUsername)
    const last = chat.messages.at(-1)
    if (!last || compareMessages(last, message) < 0) {
        chat.messages.push(message)
    } else {
        const index = chat.messages.findIndex((item) => compareMessages(item, message) > 0)
        chat.messages.splice(index, 0, message)
    }

    updatePreview(chat, message)
    if (!dto.isMine && chat !== selectedChat) chat.unreadCount += 1
}
