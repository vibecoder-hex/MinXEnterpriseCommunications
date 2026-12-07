<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, useRoute } from 'vue-router'

import ClientIcon from '@/ui/components/ClientIcon.vue'
import EmptySectionView from '@/ui/views/EmptySectionView.vue'

const route = useRoute()

const chats = [
  {
    id: 1,
    title: 'Анна Волкова',
    isGroup: false,
    initials: 'АВ',
    lastMessage: 'Посмотри, пожалуйста, обновлённый макет списка чатов.',
    lastMessageAt: '2026-12-03T11:42:00',
    timeLabel: '11:42',
    unreadCount: 2,
  },
  {
    id: 2,
    title: 'Команда MinX',
    isGroup: true,
    initials: 'М',
    lastMessage: 'Ирина: Встреча по проекту начнётся в 14:00.',
    lastMessageAt: '2026-12-03T10:18:00',
    timeLabel: '10:18',
    unreadCount: 5,
  },
  {
    id: 3,
    title: 'Максим Орлов',
    isGroup: false,
    initials: 'МО',
    lastMessage: 'Вы: Отправлю материалы после обеда.',
    lastMessageAt: '2026-12-03T09:05:00',
    timeLabel: '09:05',
    unreadCount: 0,
  },
  {
    id: 4,
    title: 'Поддержка',
    isGroup: true,
    initials: 'П',
    lastMessage: 'Олег: Доступ к тестовому стенду восстановлен.',
    lastMessageAt: '2026-12-02T16:30:00',
    timeLabel: '2 дек.',
    unreadCount: 1,
  },
  {
    id: 5,
    title: 'Елена Соколова',
    isGroup: false,
    initials: 'ЕС',
    lastMessage: 'Спасибо, получила!',
    lastMessageAt: '2026-12-02T12:15:00',
    timeLabel: '2 дек.',
    unreadCount: 0,
  },
  {
    id: 6,
    title: 'Дмитрий Ким',
    isGroup: false,
    initials: 'ДК',
    lastMessage: 'Перенесём созвон на четверг?',
    lastMessageAt: '2026-12-01T17:10:00',
    timeLabel: '1 дек.',
    unreadCount: 0,
  },
]

const selectedChat = computed(() => chats.find((chat) => String(chat.id) === route.query.chat))
</script>

<template>
  <div v-if="selectedChat" data-chat-detail class="min-w-0">
    <h1
      tabindex="-1"
      class="mb-6 text-3xl font-bold tracking-tight wrap-anywhere focus:outline-none sm:text-4xl md:mb-8"
    >
      {{ selectedChat.title }}
    </h1>

    <RouterLink
      to="/chats"
      aria-current-value="false"
      class="mb-3 inline-flex min-h-11 items-center gap-2 rounded-control bg-subtle px-3 text-sm font-medium text-ink hover:bg-action focus-visible:outline-2 focus-visible:outline-accent"
    >
      <ClientIcon name="chevron-left" class="size-5" />
      К списку чатов
    </RouterLink>

    <EmptySectionView
      icon="chats"
      :description="
        selectedChat.isGroup ? 'Групповой чат в разработке.' : 'Личный чат в разработке.'
      "
    />
  </div>
  <ul
    v-else
    aria-label="Список чатов"
    class="divide-y divide-line/30 overflow-hidden rounded-panel border border-line/30 bg-surface"
  >
    <li v-for="chat in chats" :key="chat.id">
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
          <p class="mt-1 truncate text-sm text-muted">{{ chat.lastMessage }}</p>
        </div>
        <div class="flex shrink-0 flex-col items-end gap-1">
          <time :datetime="chat.lastMessageAt" class="text-xs text-muted tabular-nums">
            {{ chat.timeLabel }}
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
</template>
