import { computed, inject, onUnmounted, provide, ref, watch, type InjectionKey } from 'vue'
import { useRoute, useRouter } from 'vue-router'

import type { MessageDto } from '@/domain/models/message-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import {
    deleteChat,
    getChats as getPrivateChats,
    getGroupChats,
} from '@/infrastructure/http/requests/chat-requests'
import { endSession, getToken } from '@/infrastructure/session'

import { ChatConnection } from './chat-connection'
import { ChatHistory } from './chat-history'
import { addMessage } from './chat-messages'
import type { Chat } from './chat-state'
import { readGroupChat, GroupChat } from './group-chat'
import { readPrivateChat, PrivateChat } from './private-chat'

const chatKey: InjectionKey<ChatSession> = Symbol('chat')

export function provideChatSession() {
    const session = new ChatSession()
    provide(chatKey, session)
    return session
}

export function useChatSession() {
    const session = inject(chatKey)
    if (!session) throw new Error('Chat session is missing.')
    return session
}

class ChatSession {
    private readonly router = useRouter()
    private readonly route = useRoute()
    private readonly request = new AbortController()
    private readonly pendingMessages = new Map<string, MessageDto[]>()
    private listVersion = 0

    readonly chats = ref<Chat[]>([])
    private readonly selectedChatId = computed(() =>
        this.route.path === '/chats' ? this.route.query.chat : undefined,
    )
    readonly selectedChat = computed(() =>
        this.chats.value.find((chat) => chat.id === this.selectedChatId.value),
    )
    readonly isLoading = ref(true)
    readonly listError = ref('')

    readonly opening
    readonly chatError
    readonly openChat
    readonly createGroupChat
    readonly loadHistory
    readonly connectionError
    readonly sendMessage

    constructor() {
        onUnmounted(() => this.request.abort())

        const showChat = this.showChat.bind(this)
        const sessionExpired = this.sessionExpired.bind(this)
        const privateChat = new PrivateChat(showChat, sessionExpired)
        const groupChat = new GroupChat(showChat)
        const history = new ChatHistory(this.request.signal, sessionExpired)
        const connection = new ChatConnection(
            this.selectedChat,
            this.receiveMessage.bind(this),
            this.refreshChats.bind(this),
            this.request.signal,
        )

        this.opening = privateChat.opening
        this.chatError = privateChat.chatError
        this.openChat = privateChat.openPrivateChat.bind(privateChat)
        this.createGroupChat = groupChat.createGroupChat.bind(groupChat)
        this.loadHistory = history.loadHistory.bind(history)
        this.connectionError = connection.connectionError
        this.sendMessage = connection.sendMessage.bind(connection)

        watch(this.selectedChat, (chat) => {
            if (!chat) return
            chat.unreadCount = 0
            void this.loadHistory(chat)
        })
    }

    private sessionExpired(error: unknown) {
        if (!(error instanceof HttpError) || error.status !== HttpStatusCode.Unauthorized) return false
        endSession()
        void this.router.replace({ path: '/login', query: { expired: '1' } })
        return true
    }

    private refreshChats() {
        // После переподключения получаем и сообщения, пропущенные во время разрыва.
        void this.loadChats()
        if (this.selectedChat.value) void this.loadHistory(this.selectedChat.value)
    }

    readonly loadChats = async () => {
        const version = ++this.listVersion
        this.listError.value = ''
        this.isLoading.value = true
        try {
            const [privateChats, groupChats] = await Promise.all([
                getPrivateChats(getToken(), this.request.signal),
                getGroupChats(getToken(), this.request.signal),
            ])
            if (this.request.signal.aborted || version !== this.listVersion) return

            const existing = new Map(this.chats.value.map((chat) => [chat.id, chat]))
            this.chats.value = [
                ...privateChats.map((dto) => readPrivateChat(dto, existing.get(dto.chatUuid))),
                ...groupChats.map((dto) => readGroupChat(dto, existing.get(dto.chatUuid))),
            ]
            for (const chat of this.chats.value) {
                const pending = this.pendingMessages.get(chat.id)
                if (!pending) continue
                this.pendingMessages.delete(chat.id)
                for (const message of pending) addMessage(chat, message, this.selectedChat.value)
            }
        } catch (error) {
            if (
                this.request.signal.aborted ||
                version !== this.listVersion ||
                this.sessionExpired(error)
            ) {
                return
            }
            this.listError.value = 'Не удалось загрузить список чатов.'
        } finally {
            if (version === this.listVersion) this.isLoading.value = false
        }
    }

    private receiveMessage(chatUuid: string, message: MessageDto) {
        const chat = this.chats.value.find((item) => item.id === chatUuid)
        if (chat) {
            addMessage(chat, message, this.selectedChat.value)
            return
        }

        const pending = this.pendingMessages.get(chatUuid) ?? []
        pending.push(message)
        this.pendingMessages.set(chatUuid, pending)
        if (pending.length === 1 || !this.isLoading.value) void this.loadChats()
    }

    private async showChat(chatUuid: string) {
        void this.loadChats()
        await this.router.push({ path: '/chats', query: { chat: chatUuid } })
    }

    readonly removeChat = async (chat: Chat) => {
        if (chat.isDeleting || chat.isSubmitting) return
        const question =
            chat.type === 'private'
                ? `Удалить чат с «${chat.title}» и всю переписку у обоих участников?`
                : `Выйти из группы «${chat.title}»? Переписка сохранится у остальных участников.`
        if (!window.confirm(question)) return

        chat.isDeleting = true
        chat.deleteError = ''
        try {
            await deleteChat(chat.id, getToken(), this.request.signal)
        } catch (error) {
            if (this.request.signal.aborted || this.sessionExpired(error)) return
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

        if (this.request.signal.aborted) return
        this.chats.value = this.chats.value.filter((item) => item.id !== chat.id)
        void this.loadChats()
        if (this.selectedChatId.value === chat.id) await this.router.replace('/chats')
    }
}
