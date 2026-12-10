<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'

import { privateChatIdPrefix, type Chat } from '@/domain/models/chat'
import { createChatClient } from '@/infrastructure/signalr/signalr-client'
import ClientIcon from '@/ui/components/ClientIcon.vue'
import MessageComposer from '@/ui/components/forms/MessageComposer.vue'
import ChatHistory from '@/ui/components/messages/ChatHistory.vue'
import EmptySectionView from './EmptySectionView.vue'

const route = useRoute()
// Храним переписку только в памяти страницы: хаб не загружает историю.
const chats = ref<ReturnType<typeof createChat>[]>([])
const selectedChatId = computed(() => (route.path === '/chats' ? route.query.chat : undefined))
const selectedChat = computed(() => chats.value.find((chat) => chat.id === selectedChatId.value))
// Используем последнее сообщение для превью и сортировки, не меняя исходный список.
const chatList = computed(() =>
  chats.value
    .map((chat) => ({ chat, lastMessage: chat.messages.at(-1) }))
    .sort(
      (left, right) =>
        (right.lastMessage?.sentAt.getTime() ?? 0) - (left.lastMessage?.sentAt.getTime() ?? 0),
    ),
)

const dateFormatter = new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'short' })
const timeFormatter = new Intl.DateTimeFormat('ru-RU', { hour: '2-digit', minute: '2-digit' })
const chatClient = createChatClient(receiveMessage)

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

onMounted(() => {
  // Не блокируем интерфейс при ошибке подключения: при отправке клиент попробует снова.
  void chatClient.connect().catch(() => undefined)
})
onUnmounted(() => {
  void chatClient.disconnect().catch(() => undefined)
})

function createChat(chat: Chat) {
  // Черновик и состояние отправки храним отдельно для каждого чата.
  return { ...chat, messages: [...chat.messages], draft: '', error: '', isSubmitting: false }
}

function formatPreviewTime(sentAt: Date) {
  const formatter =
    sentAt.toDateString() === new Date().toDateString() ? timeFormatter : dateFormatter
  return formatter.format(sentAt)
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
    chat.messages.push({ text, sentAt: new Date() })
    // Не стираем черновик, если пользователь изменил его за время отправки.
    if (chat.draft === draft) chat.draft = ''
  } catch {
    chat.error = 'Не удалось отправить сообщение. Проверьте подключение и логин получателя.'
  } finally {
    chat.isSubmitting = false
  }
}
</script>

<template>
  <section
    v-if="selectedChat"
    aria-labelledby="chat-heading"
    data-chat-detail
    class="flex h-[calc(100dvh-5.5rem)] min-h-88 min-w-0 flex-col gap-3 md:h-[calc(100dvh-3.25rem)] md:gap-5"
  >
    <header
      class="flex shrink-0 items-center gap-2 px-4 sm:gap-3 sm:px-7 md:pr-20 md:pl-0 lg:pr-25"
    >
      <RouterLink
        to="/chats"
        aria-current-value="false"
        aria-label="К списку чатов"
        title="К списку чатов"
        class="grid size-11 shrink-0 place-items-center rounded-control bg-subtle text-ink hover:bg-action focus-visible:outline-2 focus-visible:outline-accent"
      >
        <ClientIcon name="chevron-left" class="size-5" />
      </RouterLink>
      <div
        aria-hidden="true"
        class="grid size-11 shrink-0 place-items-center rounded-full bg-subtle text-sm font-semibold text-accent sm:size-12"
      >
        {{ selectedChat.initials }}
      </div>
      <div class="min-w-0">
        <h1
          id="chat-heading"
          tabindex="-1"
          class="text-xl font-bold tracking-tight wrap-anywhere focus:outline-none sm:text-2xl md:text-3xl"
        >
          {{ selectedChat.title }}
        </h1>
        <p class="mt-0.5 text-sm wrap-anywhere text-muted">
          {{
            selectedChat.recipientUsername ? `@${selectedChat.recipientUsername}` : 'Групповой чат'
          }}
        </p>
      </div>
    </header>

    <div :key="selectedChat.id" class="flex min-h-0 flex-1 flex-col">
      <ChatHistory
        :messages="selectedChat.messages"
        :show-sender="!selectedChat.recipientUsername"
      />
      <MessageComposer
        v-model="selectedChat.draft"
        :error="selectedChat.error"
        :is-submitting="selectedChat.isSubmitting"
        :disabled="!selectedChat.recipientUsername"
        @edit="selectedChat.error = ''"
        @submit="sendMessage"
      />
    </div>
  </section>
  <ul
    v-else-if="chatList.length"
    aria-label="Список чатов"
    class="divide-y divide-line/30 overflow-hidden rounded-panel border border-line/30 bg-surface"
  >
    <li v-for="{ chat, lastMessage } in chatList" :key="chat.id">
      <RouterLink
        :to="{ path: '/chats', query: { chat: chat.id } }"
        aria-current-value="false"
        class="flex items-center gap-3 px-4 py-4 transition-colors hover:bg-subtle focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-accent sm:gap-4 sm:px-6"
      >
        <div
          aria-hidden="true"
          class="grid size-11 shrink-0 place-items-center rounded-full bg-subtle text-sm font-semibold text-accent sm:size-12"
        >
          {{ chat.initials }}
        </div>
        <div class="min-w-0 flex-1">
          <h2 class="truncate font-semibold">{{ chat.title }}</h2>
          <p v-if="lastMessage" class="mt-1 truncate text-sm text-muted">
            <template v-if="!lastMessage.senderName">Вы: </template>
            <template v-else-if="!chat.recipientUsername">{{ lastMessage.senderName }}: </template>
            {{ lastMessage.text }}
          </p>
        </div>
        <div class="flex shrink-0 flex-col items-end gap-1">
          <time
            v-if="lastMessage"
            :datetime="lastMessage.sentAt.toISOString()"
            class="text-xs text-muted tabular-nums"
          >
            {{ formatPreviewTime(lastMessage.sentAt) }}
          </time>
          <span
            v-if="chat.unreadCount > 0"
            class="min-w-5 rounded-full bg-action px-1.5 py-0.5 text-center text-xs font-semibold text-ink"
          >
            <span class="sr-only">Непрочитанных сообщений: </span>{{ chat.unreadCount }}
          </span>
        </div>
      </RouterLink>
    </li>
  </ul>
  <EmptySectionView v-else icon="chats" heading="Чатов пока нет" />
</template>
