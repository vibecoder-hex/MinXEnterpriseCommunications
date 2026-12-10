export const privateChatIdPrefix = 'user:'

export interface ChatMessage {
  text: string
  sentAt: Date
  senderName?: string
}

export interface Chat {
  id: string
  title: string
  initials: string
  recipientUsername?: string
  messages: ChatMessage[]
  unreadCount: number
}
