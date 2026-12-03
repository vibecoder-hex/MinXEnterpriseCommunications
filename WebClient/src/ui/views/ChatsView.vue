<script setup lang="ts">
import { computed, ref, useTemplateRef, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'

import ClientIcon from '@/ui/components/ClientIcon.vue'
import EmptySectionView from '@/ui/views/EmptySectionView.vue'

const route = useRoute()
const chatListButton = useTemplateRef<HTMLButtonElement>('chatListButton')
const isChatListOpen = ref(false)
const isChatListCollapsed = ref(false)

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
const isChatListCompact = computed(() => Boolean(selectedChat.value && isChatListCollapsed.value))

watch(selectedChat, (chat) => {
  isChatListOpen.value = !chat
})

function closeChatList() {
  if (!isChatListOpen.value) return

  isChatListOpen.value = false
  chatListButton.value?.focus()
}
</script>

<template>
  <div
    class="md:grid md:grid-cols-[minmax(0,1fr)_minmax(0,var(--chat-list-width))] md:items-start motion-safe:md:transition-[grid-template-columns,column-gap] motion-safe:md:duration-300 motion-safe:md:ease-out"
    :class="{
      'md:gap-x-4': selectedChat,
      'md:gap-x-0 md:[--chat-list-width:100%]': !selectedChat,
      'md:[--chat-list-width:4rem]': isChatListCompact,
      'md:[--chat-list-width:clamp(12rem,38%,21rem)]': selectedChat && !isChatListCompact,
    }"
  >
    <div class="relative min-w-0 md:col-start-2 md:row-start-1" @keydown.esc="closeChatList">
      <button
        ref="chatListButton"
        type="button"
        class="flex min-h-11 w-full cursor-pointer items-center justify-between gap-2 rounded-control bg-subtle px-4 text-sm font-medium text-ink hover:bg-action focus-visible:outline-2 focus-visible:outline-accent md:hidden"
        :aria-expanded="isChatListOpen"
        aria-controls="chat-list"
        @click="isChatListOpen = !isChatListOpen"
      >
        Список чатов
        <ClientIcon
          name="chevron-left"
          class="size-5"
          :class="isChatListOpen ? 'rotate-90' : '-rotate-90'"
        />
      </button>

      <button
        v-if="selectedChat"
        type="button"
        class="mb-3 hidden size-11 cursor-pointer place-items-center rounded-control bg-subtle text-ink hover:bg-action focus-visible:outline-2 focus-visible:outline-accent md:grid"
        :class="isChatListCompact ? 'mx-auto' : 'ml-auto'"
        :aria-label="isChatListCompact ? 'Развернуть список чатов' : 'Свернуть список чатов'"
        :title="isChatListCompact ? 'Развернуть список чатов' : 'Свернуть список чатов'"
        :aria-expanded="!isChatListCompact"
        aria-controls="chat-list"
        @click="isChatListCollapsed = !isChatListCollapsed"
      >
        <ClientIcon
          name="chevron-left"
          class="size-5"
          :class="{ 'rotate-180': !isChatListCompact }"
        />
      </button>

      <ul
        id="chat-list"
        aria-label="Список чатов"
        class="absolute inset-x-0 top-full z-[1] mt-2 max-h-[max(4rem,min(50dvh,calc(100dvh-18rem-env(safe-area-inset-bottom))))] divide-y divide-line/30 overflow-y-auto overscroll-contain rounded-panel border border-line/30 bg-surface shadow-lg md:static md:mt-0 md:block md:max-h-none md:shadow-none"
        :class="{ hidden: !isChatListOpen }"
      >
        <li v-for="chat in chats" :key="chat.id">
          <RouterLink
            :to="{ path: '/chats', query: { chat: chat.id } }"
            :aria-current-value="selectedChat?.id === chat.id ? 'page' : 'false'"
            :title="isChatListCompact ? chat.title : undefined"
            class="flex items-center gap-3 px-4 py-4 transition-colors hover:bg-subtle focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-accent aria-[current=page]:bg-action sm:gap-4 sm:px-6"
            :class="{
              'md:justify-center md:px-0 md:py-2': isChatListCompact,
              'md:gap-2 md:px-3': selectedChat && !isChatListCompact,
            }"
            @click.exact="selectedChat?.id === chat.id && closeChatList()"
          >
            <div
              aria-hidden="true"
              class="grid size-11 shrink-0 place-items-center rounded-full bg-subtle text-sm font-semibold text-accent sm:size-12"
            >
              {{ chat.initials }}
            </div>
            <div class="min-w-0 flex-1" :class="{ 'md:sr-only': isChatListCompact }">
              <h2 class="truncate font-semibold">{{ chat.title }}</h2>
              <p class="mt-1 truncate text-sm text-muted">{{ chat.lastMessage }}</p>
            </div>
            <div
              class="flex shrink-0 flex-col items-end gap-1"
              :class="{
                'md:sr-only': isChatListCompact,
                'md:max-lg:sr-only': selectedChat && !isChatListCompact,
              }"
            >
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
    </div>

    <Transition
      mode="out-in"
      enter-active-class="motion-safe:transition motion-safe:duration-300 motion-safe:ease-out motion-safe:md:overflow-clip"
      enter-from-class="motion-safe:translate-y-2 motion-safe:opacity-0"
      leave-active-class="motion-safe:transition-opacity motion-safe:duration-100 motion-safe:ease-in motion-safe:md:overflow-clip"
      leave-to-class="motion-safe:opacity-0"
    >
      <div
        v-if="selectedChat"
        :key="selectedChat.id"
        class="mt-4 min-w-0 md:col-start-1 md:row-start-1 md:mt-0"
      >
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
          :heading="selectedChat.title"
          :description="
            selectedChat.isGroup ? 'Групповой чат в разработке.' : 'Личный чат в разработке.'
          "
        />
      </div>
    </Transition>
  </div>
</template>
