export interface ChatMessage {
    messageUuid: string
    text: string
    microseconds: number
    sentAt: Date
    senderName?: string
}
