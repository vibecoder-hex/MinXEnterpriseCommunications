import type { UserStatus } from '../enums/user'
import type { MessageDto } from './message-dto'

export interface ChatDto {
    chatUuid: string
    recipientUsername: string
    creationTime: string
    lastMessage: MessageDto | null
}

export interface PrivateChatDto {
    chatUuid: string
    recipientUuid: string
    recipientUsername: string
}

export interface ChatMemberDto {
    userUuid: string
    username: string
    mediaUrl: string | null
    status: UserStatus
    isMe: boolean
}

export interface GroupChatDto {
    chatUuid: string
    name: string | null
    creationTime: string
    members: ChatMemberDto[]
    lastMessage?: MessageDto | null
}
