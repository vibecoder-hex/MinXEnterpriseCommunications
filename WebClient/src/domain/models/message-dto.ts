export interface MessageDto {
    messageUuid: string
    text: string
    sendingTime: string
    isMine: boolean
    senderUsername?: string | null
}

export interface MessagePageDto {
    messages: MessageDto[]
    hasMore: boolean
}
