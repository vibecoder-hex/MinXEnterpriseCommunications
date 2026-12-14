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

import { privateChatIdPrefix, type Chat } from '@/domain/models/chat'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { getProfile } from '@/infrastructure/http/requests/user-requests'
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

function createChatSession() {
  const router = useRouter()
  const route = useRoute()
  // Храним переписку только в памяти страницы: хаб не загружает историю.
  const chats = ref<ReturnType<typeof createChat>[]>([])
  const selectedChatId = computed(() => (route.path === '/chats' ? route.query.chat : undefined))
  const selectedChat = computed(() => chats.value.find((chat) => chat.id === selectedChatId.value))

  const connectionError = ref('')
  const request = new AbortController()
  const chatClient = createChatClient(receiveMessage, reconnect)
  let retry: number | undefined
  let retryDelay = 3000

  watch(
    selectedChatId,
    (chatId) => {
      if (typeof chatId !== 'string' || !chatId.startsWith(privateChatIdPrefix)) return

      const username = chatId.slice(privateChatIdPrefix.length)
      if (username.trim()) getOrCreatePrivateChat(username)
    },
    { immediate: true },
  )

  watch(
    selectedChat,
    (chat) => {
      if (chat) chat.unreadCount = 0
    },
    { immediate: true },
  )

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
      void checkSession()
      reconnect()
    }
  }

  function reconnect() {
    if (request.signal.aborted) return
    connectionError.value = 'Нет связи с чатом. Пробуем подключиться снова…'
    window.clearTimeout(retry)
    retry = window.setTimeout(connect, retryDelay)
    retryDelay = Math.min(retryDelay * 2, 30000)
  }

  async function checkSession() {
    try {
      await getProfile(getToken(), request.signal)
    } catch (error) {
      if (request.signal.aborted) return
      if (error instanceof HttpError && error.status === HttpStatusCode.Unauthorized) {
        endSession()
        await router.replace({ path: '/login', query: { expired: '1' } })
      }
    }
  }

  function createChat(chat: Chat) {
    // Черновик и состояние отправки храним отдельно для каждого чата.
    return { ...chat, messages: [...chat.messages], draft: '', error: '', isSubmitting: false }
  }

  function getOrCreatePrivateChat(username: string) {
    const id = `${privateChatIdPrefix}${username}`
    const existingChat = chats.value.find((chat) => chat.id === id)
    if (existingChat) return existingChat

    const chat = createChat({
      id,
      title: username,
      initials: username.charAt(0).toUpperCase(),
      recipientUsername: username,
      messages: [],
      unreadCount: 0,
    })
    chats.value.push(chat)
    return chat
  }

  function receiveMessage(senderUsername: string, text: string) {
    const chat = getOrCreatePrivateChat(senderUsername)
    chat.messages.push({ text, senderName: chat.title, sentAt: new Date() })
    if (chat.id !== selectedChatId.value) chat.unreadCount += 1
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
      chat.messages.push({ text, sentAt: new Date() })
      // Не стираем черновик, если пользователь изменил его за время отправки.
      if (chat.draft === draft) chat.draft = ''
    } catch {
      chat.error = 'Не удалось отправить сообщение. Проверьте подключение и логин получателя.'
    } finally {
      chat.isSubmitting = false
    }
  }

  return { chats, selectedChat, sendMessage, connectionError }
}
