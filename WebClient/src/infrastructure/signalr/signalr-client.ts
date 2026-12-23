import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'

import type { MessageDto } from '@/domain/models/message-dto'

import { getToken } from '../session'

const chatHubUrl = `${(import.meta.env.VITE_API_BASE_URL || '/api').replace(/\/+$/, '')}/Chat`

export function createChatClient(
    receiveMessage: (chatUuid: string, message: MessageDto) => void,
    reconnect: () => void,
) {
    const connection = new HubConnectionBuilder()
        .withUrl(chatHubUrl, { accessTokenFactory: () => getToken() ?? '' })
        .configureLogging(LogLevel.Warning)
        .build()

    connection.on('ReceiveMessage', receiveMessage)
    connection.onclose(reconnect)

    let connecting: Promise<void> | undefined

    function connect() {
        if (connecting) return connecting
        if (connection.state !== HubConnectionState.Disconnected) return Promise.resolve()

        connecting = connection.start().finally(() => {
            connecting = undefined
        })
        return connecting
    }

    async function sendMessageToUser(targetUsername: string, message: string) {
        await connect()
        await connection.invoke<void>('SendMessageToUser', targetUsername, message)
    }

    async function sendMessageToGroup(chatUuid: string, message: string) {
        await connect()
        await connection.invoke<void>('SendMessageToGroup', chatUuid, message)
    }

    function disconnect() {
        connection.off('ReceiveMessage', receiveMessage)
        return connection.stop()
    }

    return { connect, sendMessageToUser, sendMessageToGroup, disconnect }
}
