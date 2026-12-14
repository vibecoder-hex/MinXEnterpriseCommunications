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
