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
    sentAt: new Date(message.sendingTime),
    senderName: message.isMine ? undefined : (message.senderUsername ?? username),
  }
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
  const chatClient = createChatClient(receiveMessage, receiveGroupMessage, reconnect)
  const pendingPrivateUnread = new Map<string, number>()
  const pendingGroupUnread = new Map<string, number>()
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

  function readPrivateChat(dto: ChatDto, existing: Chat | undefined) {
    const chat = existing?.type === 'private' ? existing : createPrivateChat(dto)
    chat.lastMessage = dto.lastMessage
      ? toMessage(dto.lastMessage, dto.recipientUsername)
      : undefined
    chat.unreadCount += pendingPrivateUnread.get(dto.recipientUsername) ?? 0
    pendingPrivateUnread.delete(dto.recipientUsername)
    return chat
  }

  function readGroupChat(dto: GroupChatDto, existing: Chat | undefined) {
    const chat = existing?.type === 'group' ? existing : createGroupChat(dto)
    chat.members = dto.members
    chat.lastMessage = dto.lastMessage ? toMessage(dto.lastMessage, '') : undefined
    chat.unreadCount += pendingGroupUnread.get(dto.chatUuid) ?? 0
    pendingGroupUnread.delete(dto.chatUuid)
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
      const active = selectedChat.value
      chats.value = [
        ...privateChats.map((dto) => readPrivateChat(dto, existing.get(dto.chatUuid))),
        ...groupChats.map((dto) => readGroupChat(dto, existing.get(dto.chatUuid))),
      ]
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
    const chat = chats.value.find(
      (item) => item.type === 'private' && item.recipientUsername === senderUsername,
    )
    if (!chat) {
      pendingPrivateUnread.set(senderUsername, (pendingPrivateUnread.get(senderUsername) ?? 0) + 1)
      void loadChats()
      return
    }
    if (chat !== selectedChat.value) chat.unreadCount += 1
    void loadHistory(chat)
  }

  function receiveGroupMessage(chatUuid: string, isMine: boolean) {
    const chat = chats.value.find((item) => item.type === 'group' && item.id === chatUuid)
    if (!chat) {
      if (!isMine) pendingGroupUnread.set(chatUuid, (pendingGroupUnread.get(chatUuid) ?? 0) + 1)
      void loadChats()
      return
    }

    if (!isMine && chat !== selectedChat.value) chat.unreadCount += 1
    void loadHistory(chat)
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
        void loadHistory(chat)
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
