import {
    computed,
    inject,
    onMounted,
    onUnmounted,
    provide,
    ref,
    watch,
    type InjectionKey,
} from 'vue'
import { useRoute, useRouter } from 'vue-router'

import type { ChatMessage } from '@/domain/models/chat'
import type { ChatDto, GroupChatDto } from '@/domain/models/chat-dto'
import type { MessageDto } from '@/domain/models/message-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import {
    createGroupChat as requestGroupChat,
    deleteChat,
    getChats as getPrivateChats,
    getGroupChats,
    openPrivateChat as requestPrivateChat,
} from '@/infrastructure/http/requests/chat-requests'
import { getMessages } from '@/infrastructure/http/requests/message-requests'
import { endSession, getToken } from '@/infrastructure/session'
import { createChatClient } from '@/infrastructure/signalr/signalr-client'

const chatKey: InjectionKey<ReturnType<typeof createChatSession>> = Symbol('chat')

export function provideChatSession() {
    const session = createChatSession()
    provide(chatKey, session)
    return session
}

export function useChatSession() {
    const session = inject(chatKey)
    if (!session) throw new Error('Chat session is missing.')
    return session
}

function toMessage(message: MessageDto, username: string): ChatMessage {
    return {
        messageUuid: message.messageUuid,
        text: message.text,
        // Date отбрасывает доли миллисекунды, по которым PostgreSQL сортирует сообщения.
        microseconds: Number(message.sendingTime.match(/\.(\d+)/)?.[1]?.padEnd(6, '0').slice(3, 6) ?? 0),
        sentAt: new Date(message.sendingTime),
        senderName: message.isMine ? undefined : (message.senderUsername ?? username),
    }
}

function compareMessages(left: ChatMessage, right: ChatMessage) {
    return (
        left.sentAt.getTime() - right.sentAt.getTime() ||
        left.microseconds - right.microseconds ||
        left.messageUuid.localeCompare(right.messageUuid)
    )
}

function createChatState(id: string, title: string, creationTime: string) {
    return {
        id,
        title,
        initials: title.charAt(0).toUpperCase(),
        createdAt: new Date(creationTime),
        lastMessage: undefined as ChatMessage | undefined,
        messages: [] as ChatMessage[],
        unreadCount: 0,
        draft: '',
        error: '',
        isSubmitting: false,
        isDeleting: false,
        deleteError: '',
        historyError: '',
        retryOlder: false,
        isLoading: false,
        hasMore: false,
        refreshPending: false,
        historyAnchor: undefined as string | undefined,
    }
}

function createPrivateChat(dto: ChatDto) {
    return {
        ...createChatState(dto.chatUuid, dto.recipientUsername, dto.creationTime),
        type: 'private' as const,
        recipientUsername: dto.recipientUsername,
        members: undefined,
    }
}

function createGroupChat(dto: GroupChatDto) {
    return {
        ...createChatState(dto.chatUuid, dto.name || 'Групповой чат', dto.creationTime),
        type: 'group' as const,
        recipientUsername: '',
        members: dto.members,
    }
}

type Chat = ReturnType<typeof createPrivateChat> | ReturnType<typeof createGroupChat>

function createChatSession() {
    const router = useRouter()
    const route = useRoute()
    const chats = ref<Chat[]>([])
    const selectedChatId = computed(() => (route.path === '/chats' ? route.query.chat : undefined))
    const selectedChat = computed(() => chats.value.find((chat) => chat.id === selectedChatId.value))
    const isLoading = ref(true)
    const listError = ref('')
    const opening = ref(false)
    const chatError = ref('')
    let openRequest: AbortController | undefined
    const connectionError = ref('')
    const request = new AbortController()
    const chatClient = createChatClient(receiveMessage, reconnect)
    const pendingMessages = new Map<string, MessageDto[]>()
    let retry: number | undefined
    let retryDelay = 3000
    let listVersion = 0

    watch(
        () => route.fullPath,
        () => {
            openRequest?.abort()
            opening.value = false
            chatError.value = ''
        },
    )

    watch(selectedChat, (chat) => {
        if (!chat) return
        chat.unreadCount = 0
        void loadHistory(chat)
    })

    onMounted(connect)
    onUnmounted(() => {
        request.abort()
        openRequest?.abort()
        window.clearTimeout(retry)
        void chatClient.disconnect().catch(() => undefined)
    })

    async function connect() {
        try {
            await chatClient.connect()
            connectionError.value = ''
            retryDelay = 3000
        } catch {
            if (request.signal.aborted) return
            reconnect()
        }
        // После переподключения получаем и сообщения, пропущенные во время разрыва.
        if (!request.signal.aborted) {
            void loadChats()
            if (selectedChat.value) void loadHistory(selectedChat.value)
        }
    }

    function reconnect() {
        if (request.signal.aborted) return
        connectionError.value = 'Нет связи с чатом. Пробуем подключиться снова…'
        window.clearTimeout(retry)
        retry = window.setTimeout(connect, retryDelay)
        retryDelay = Math.min(retryDelay * 2, 30000)
    }

    function sessionExpired(error: unknown) {
        if (!(error instanceof HttpError) || error.status !== HttpStatusCode.Unauthorized) return false
        endSession()
        void router.replace({ path: '/login', query: { expired: '1' } })
        return true
    }

    function updatePreview(chat: Chat, message: ChatMessage) {
        if (!chat.lastMessage || compareMessages(message, chat.lastMessage) > 0) {
            chat.lastMessage = message
        }
    }

    function readPrivateChat(dto: ChatDto, existing: Chat | undefined) {
        const chat = existing?.type === 'private' ? existing : createPrivateChat(dto)
        if (dto.lastMessage) updatePreview(chat, toMessage(dto.lastMessage, dto.recipientUsername))
        return chat
    }

    function readGroupChat(dto: GroupChatDto, existing: Chat | undefined) {
        const chat = existing?.type === 'group' ? existing : createGroupChat(dto)
        chat.members = dto.members
        if (dto.lastMessage) updatePreview(chat, toMessage(dto.lastMessage, ''))
        return chat
    }

    async function loadChats() {
        const version = ++listVersion
        listError.value = ''
        isLoading.value = true
        try {
            const [privateChats, groupChats] = await Promise.all([
                getPrivateChats(getToken(), request.signal),
                getGroupChats(getToken(), request.signal),
            ])
            if (request.signal.aborted || version !== listVersion) return

            const existing = new Map(chats.value.map((chat) => [chat.id, chat]))
            chats.value = [
                ...privateChats.map((dto) => readPrivateChat(dto, existing.get(dto.chatUuid))),
                ...groupChats.map((dto) => readGroupChat(dto, existing.get(dto.chatUuid))),
            ]
            for (const chat of chats.value) {
                const pending = pendingMessages.get(chat.id)
                if (!pending) continue
                pendingMessages.delete(chat.id)
                for (const message of pending) addMessage(chat, message)
            }
        } catch (error) {
            if (request.signal.aborted || version !== listVersion || sessionExpired(error)) return
            listError.value = 'Не удалось загрузить список чатов.'
        } finally {
            if (version === listVersion) isLoading.value = false
        }
    }

    async function loadHistory(chat: Chat, older = false) {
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
                const page = await getMessages(chat.id, before, getToken(), request.signal)
                if (request.signal.aborted) return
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
            if (request.signal.aborted || sessionExpired(error)) return
            chat.retryOlder = older
            chat.historyError = 'Не удалось загрузить сообщения.'
        } finally {
            chat.isLoading = false
            if (chat.refreshPending && !request.signal.aborted) {
                chat.refreshPending = false
                void loadHistory(chat)
            }
        }
    }

    function addMessage(chat: Chat, dto: MessageDto) {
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
        if (!dto.isMine && chat !== selectedChat.value) chat.unreadCount += 1
    }

    function receiveMessage(chatUuid: string, message: MessageDto) {
        const chat = chats.value.find((item) => item.id === chatUuid)
        if (chat) {
            addMessage(chat, message)
            return
        }

        const pending = pendingMessages.get(chatUuid) ?? []
        pending.push(message)
        pendingMessages.set(chatUuid, pending)
        if (pending.length === 1 || !isLoading.value) void loadChats()
    }

    async function showChat(chatUuid: string) {
        void loadChats()
        await router.push({ path: '/chats', query: { chat: chatUuid } })
    }

    async function openPrivateChat(username: string) {
        if (opening.value) return
        openRequest = new AbortController()
        const { signal } = openRequest
        opening.value = true
        chatError.value = ''
        try {
            const chat = await requestPrivateChat(username, getToken(), signal)
            if (signal.aborted) return
            await showChat(chat.chatUuid)
        } catch (error) {
            if (signal.aborted || sessionExpired(error)) return
            chatError.value =
                error instanceof HttpError && error.status === HttpStatusCode.BadRequest
                    ? 'Нельзя открыть чат с самим собой.'
                    : 'Не удалось открыть чат. Попробуйте ещё раз.'
        } finally {
            if (!signal.aborted) opening.value = false
        }
    }

    async function createGroup(name: string, userUuids: string[], signal: AbortSignal) {
        const group = await requestGroupChat(name, userUuids, getToken(), signal)
        if (signal.aborted) return
        await showChat(group.chatUuid)
    }

    async function sendMessage(text: string) {
        const chat = selectedChat.value
        if (!chat || chat.isSubmitting || chat.isDeleting) return

        const draft = chat.draft
        chat.error = ''
        chat.isSubmitting = true

        try {
            if (chat.type === 'private') {
                await chatClient.sendMessageToUser(chat.recipientUsername, text)
            } else {
                await chatClient.sendMessageToGroup(chat.id, text)
            }
            connectionError.value = ''
            // Не стираем черновик, если пользователь изменил его за время отправки.
            if (chat.draft === draft) chat.draft = ''
        } catch {
            chat.error = 'Не удалось отправить сообщение. Попробуйте ещё раз.'
        } finally {
            chat.isSubmitting = false
        }
    }

    async function removeChat(chat: Chat) {
        if (chat.isDeleting || chat.isSubmitting) return
        const question =
            chat.type === 'private'
                ? `Удалить чат с «${chat.title}» и всю переписку у обоих участников?`
                : `Выйти из группы «${chat.title}»? Переписка сохранится у остальных участников.`
        if (!window.confirm(question)) return

        chat.isDeleting = true
        chat.deleteError = ''
        try {
            await deleteChat(chat.id, getToken(), request.signal)
        } catch (error) {
            if (request.signal.aborted || sessionExpired(error)) return
            if (!(error instanceof HttpError) || error.status !== HttpStatusCode.NotFound) {
                chat.deleteError =
                    chat.type === 'private'
                        ? 'Не удалось удалить чат. Попробуйте ещё раз.'
                        : 'Не удалось выйти из группы. Попробуйте ещё раз.'
                return
            }
        } finally {
            chat.isDeleting = false
        }

        if (request.signal.aborted) return
        chats.value = chats.value.filter((item) => item.id !== chat.id)
        void loadChats()
        if (selectedChatId.value === chat.id) await router.replace('/chats')
    }

    return {
        chats,
        selectedChat,
        openChat: openPrivateChat,
        createGroupChat: createGroup,
        opening,
        chatError,
        sendMessage,
        removeChat,
        connectionError,
        isLoading,
        listError,
        loadChats,
        loadHistory,
    }
}
