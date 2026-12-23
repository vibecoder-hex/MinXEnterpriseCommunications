<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'

import type { ChatMessage } from '@/domain/models/chat'

const props = defineProps<{
    chats: {
        id: string
        title: string
        initials: string
        recipientUsername: string
        createdAt: Date
        lastMessage?: ChatMessage
        unreadCount: number
    }[]
}>()

// Используем последнее сообщение для превью и сортировки, не меняя исходный список.
const chatList = computed(() =>
    props.chats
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
    <ul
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
                    <p v-if="!chat.recipientUsername && !lastMessage" class="mt-1 text-sm text-muted">
                        Групповой чат
                    </p>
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
</template>
