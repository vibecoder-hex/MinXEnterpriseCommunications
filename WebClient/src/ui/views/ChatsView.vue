<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'

import ClientIcon from '@/ui/components/ClientIcon.vue'
import MessageComposer from '@/ui/components/forms/MessageComposer.vue'
import ChatHistory from '@/ui/components/messages/ChatHistory.vue'
import { useChatSession } from './chat-session'
import EmptySectionView from './EmptySectionView.vue'

const {
  chats,
  selectedChat,
  sendMessage,
  connectionError,
  isLoading,
  listError,
  loadChats,
  loadHistory,
} = useChatSession()
// Используем последнее сообщение для превью и сортировки, не меняя исходный список.
const chatList = computed(() =>
  chats.value
    .map((chat) => ({ chat, lastMessage: chat.lastMessage }))
    .sort(
      (left, right) =>
        (right.lastMessage?.sentAt ?? right.chat.createdAt).getTime() -
        (left.lastMessage?.sentAt ?? left.chat.createdAt).getTime(),
    ),
)

const dateFormatter = new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'short' })
const timeFormatter = new Intl.DateTimeFormat('ru-RU', { hour: '2-digit', minute: '2-digit' })

function formatPreviewTime(sentAt: Date) {
  const formatter =
    sentAt.toDateString() === new Date().toDateString() ? timeFormatter : dateFormatter
  return formatter.format(sentAt)
}
</script>

<template>
  <p v-if="connectionError && !selectedChat" role="alert" class="mb-3 text-error">
    {{ connectionError }}
  </p>
  <div v-if="listError && !selectedChat" role="alert" class="mb-3 text-error">
    {{ listError }}
    <button
      type="button"
      class="p-2 text-ink underline focus-visible:outline-accent"
      @click="loadChats"
    >
      Повторить
    </button>
  </div>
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
        :is-loading="selectedChat.isLoading"
        :has-more="selectedChat.hasMore"
        :error="selectedChat.historyError"
        @load-older="loadHistory(selectedChat, true)"
        @retry="loadHistory(selectedChat, selectedChat.retryOlder)"
      />
      <MessageComposer
        v-model="selectedChat.draft"
        :error="connectionError || selectedChat.error"
        :is-submitting="selectedChat.isSubmitting"
        :disabled="!selectedChat.recipientUsername"
        @edit="selectedChat.error = ''"
        @submit="sendMessage"
      />
    </div>
  </section>
  <p v-else-if="isLoading && !chats.length" role="status" class="text-muted">Загружаем чаты…</p>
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
  <EmptySectionView v-else-if="!listError" icon="chats" heading="Чатов пока нет" />
</template>
