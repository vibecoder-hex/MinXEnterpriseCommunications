<script setup lang="ts">
import { nextTick, useTemplateRef, watch } from 'vue'

import type { ChatMessage } from '@/domain/models/chat'
import MessageBubble from '@/ui/components/messages/MessageBubble.vue'

const props = defineProps<{
    messages: readonly ChatMessage[]
    showSender: boolean
    isLoading: boolean
    hasMore: boolean
    error: string
}>()

defineEmits<{ loadOlder: []; retry: [] }>()

const history = useTemplateRef<HTMLDivElement>('history')
const dateFormatter = new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'long' })
const timeFormatter = new Intl.DateTimeFormat('ru-RU', { hour: '2-digit', minute: '2-digit' })

watch(
    () => props.messages.at(-1)?.messageUuid,
    () => {
        const container = history.value
        if (!container) return

        // В flex-col-reverse конец истории — scrollTop = 0, а прокрутка вверх даёт отрицательное значение.
        if (container.scrollTop >= -48 || !props.messages.at(-1)?.senderName) {
            void nextTick(() => {
                container.scrollTop = 0
            })
        }
    },
)
</script>

<template>
    <div
        ref="history"
        role="log"
        aria-label="История сообщений"
        tabindex="0"
        class="flex min-h-0 flex-1 flex-col-reverse overflow-y-auto overscroll-contain bg-page focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-accent"
    >
        <ol class="flex shrink-0 flex-col gap-3 p-3 sm:p-5 md:px-6">
            <li v-for="(message, index) in messages" :key="message.messageUuid" class="min-w-0">
                <div
                    v-if="message.sentAt.toDateString() !== messages[index - 1]?.sentAt.toDateString()"
                    class="mb-3 flex justify-center"
                >
                    <time
                        :datetime="message.sentAt.toISOString()"
                        class="rounded-control bg-surface px-3 py-1 text-xs font-medium text-muted"
                    >
                        {{ dateFormatter.format(message.sentAt) }}
                    </time>
                </div>
                <MessageBubble
                    :message="message"
                    :time-label="timeFormatter.format(message.sentAt)"
                    :show-sender="showSender"
                />
            </li>
        </ol>
        <p v-if="error" role="alert" class="shrink-0 text-center text-sm text-error">
            {{ error }}
            <button
                type="button"
                class="p-2 text-ink underline focus-visible:outline-accent"
                @click="$emit('retry')"
            >
                Повторить
            </button>
        </p>
        <p
            v-else-if="isLoading && !messages.length"
            role="status"
            class="text-center text-sm text-muted"
        >
            Загружаем сообщения…
        </p>
        <button
            v-else-if="hasMore"
            type="button"
            :disabled="isLoading"
            class="min-h-11 shrink-0 self-center rounded-control bg-subtle px-4 text-sm text-ink hover:bg-action focus-visible:outline-2 focus-visible:outline-accent"
            @click="$emit('loadOlder')"
        >
            {{ isLoading ? 'Загружаем…' : 'Загрузить предыдущие сообщения' }}
        </button>
    </div>
</template>
