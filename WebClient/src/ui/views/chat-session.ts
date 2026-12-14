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
import type { ChatDto } from '@/domain/models/chat-dto'
import type { MessageDto } from '@/domain/models/message-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { getChats } from '@/infrastructure/http/requests/chat-requests'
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
    sentAt: new Date(message.sendingTime),
    senderName: message.isMine ? undefined : username,
  }
}

function createChat(dto: ChatDto) {
  return {
    id: dto.chatUuid,
    title: dto.recipientUsername,
    initials: dto.recipientUsername.charAt(0).toUpperCase(),
    recipientUsername: dto.recipientUsername,
    createdAt: new Date(dto.creationTime),
    lastMessage: dto.lastMessage ? toMessage(dto.lastMessage, dto.recipientUsername) : undefined,
    messages: [] as ChatMessage[],
    unreadCount: 0,
    draft: '',
    error: '',
    isSubmitting: false,
    historyError: '',
    retryOlder: false,
    isLoading: false,
    hasMore: false,
    refreshPending: false,
  }
}

type Chat = ReturnType<typeof createChat>

function createChatSession() {
  const router = useRouter()
  const route = useRoute()
  const chats = ref<Chat[]>([])
  const selectedChatId = computed(() => (route.path === '/chats' ? route.query.chat : undefined))
  const selectedChat = computed(() => chats.value.find((chat) => chat.id === selectedChatId.value))
  const isLoading = ref(true)
  const listError = ref('')
  const connectionError = ref('')
  const request = new AbortController()
  const chatClient = createChatClient(receiveMessage, reconnect)
  const pendingUnread = new Map<string, number>()
  let retry: number | undefined
  let retryDelay = 3000
  let listVersion = 0

  watch(selectedChat, (chat) => {
    if (!chat) return
    chat.unreadCount = 0
    void loadHistory(chat)
  })

  onMounted(connect)
  onUnmounted(() => {
    request.abort()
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
    if (!request.signal.aborted) void loadChats()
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

  async function loadChats() {
    const version = ++listVersion
    listError.value = ''
    isLoading.value = true
    try {
      const data = await getChats(getToken(), request.signal)
      if (request.signal.aborted || version !== listVersion) return

      const existing = new Map(chats.value.map((chat) => [chat.id, chat]))
      const active = selectedChat.value
      chats.value = data.map((dto) => {
        const chat = existing.get(dto.chatUuid)
        if (!chat) {
          const created = createChat(dto)
          created.unreadCount = pendingUnread.get(dto.recipientUsername) ?? 0
          pendingUnread.delete(dto.recipientUsername)
          return created
        }

        chat.lastMessage = dto.lastMessage
          ? toMessage(dto.lastMessage, dto.recipientUsername)
          : undefined
        return chat
      })
      if (active && active === selectedChat.value) void loadHistory(active)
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
    const before = older ? chat.messages[0]?.messageUuid : undefined
    try {
      const page = await getMessages(chat.id, before, getToken(), request.signal)
      if (request.signal.aborted) return
      const messages = page.messages.map((message) => toMessage(message, chat.recipientUsername))
      if (older) {
        chat.messages.unshift(...messages)
        chat.hasMore = page.hasMore
      } else {
        // При пересечении страниц сохраняем уже загруженную часть истории.
        const first = chat.messages.findIndex(
          (message) => message.messageUuid === messages[0]?.messageUuid,
        )
        if (first > 0) {
          chat.messages.splice(first, chat.messages.length - first, ...messages)
        } else {
          chat.messages = messages
          chat.hasMore = page.hasMore
        }
        chat.lastMessage = messages.at(-1)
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

  function receiveMessage(senderUsername: string) {
    const chat = chats.value.find((item) => item.recipientUsername === senderUsername)
    if (!chat) {
      pendingUnread.set(senderUsername, (pendingUnread.get(senderUsername) ?? 0) + 1)
      void loadChats()
      return
    }
    if (chat !== selectedChat.value) chat.unreadCount += 1
    void loadHistory(chat)
  }

  async function sendMessage(text: string) {
    const chat = selectedChat.value
    if (!chat?.recipientUsername || chat.isSubmitting) return

    const draft = chat.draft
    chat.error = ''
    chat.isSubmitting = true

    try {
      await chatClient.sendMessageToUser(chat.recipientUsername, text)
      connectionError.value = ''
      void loadHistory(chat)
      // Не стираем черновик, если пользователь изменил его за время отправки.
      if (chat.draft === draft) chat.draft = ''
    } catch {
      chat.error = 'Не удалось отправить сообщение. Проверьте подключение и логин получателя.'
    } finally {
      chat.isSubmitting = false
    }
  }

  return {
    chats,
    selectedChat,
    sendMessage,
    connectionError,
    isLoading,
    listError,
    loadChats,
    loadHistory,
  }
}
