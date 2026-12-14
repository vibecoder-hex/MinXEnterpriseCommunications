export interface MessageDto {
  messageUuid: string
  text: string
  sendingTime: string
  isMine: boolean
}

export interface MessagePageDto {
  messages: MessageDto[]
  hasMore: boolean
}
