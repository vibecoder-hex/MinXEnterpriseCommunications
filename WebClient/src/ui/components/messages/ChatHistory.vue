<script setup lang="ts">
import { nextTick, useTemplateRef, watch } from 'vue'

import type { ChatMessage } from '@/domain/models/chat'
import MessageBubble from '@/ui/components/messages/MessageBubble.vue'

const props = defineProps<{
  messages: readonly ChatMessage[]
  showSender: boolean
}>()

const history = useTemplateRef<HTMLDivElement>('history')
const dateFormatter = new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'long' })
const timeFormatter = new Intl.DateTimeFormat('ru-RU', { hour: '2-digit', minute: '2-digit' })

watch(
  () => props.messages.length,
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
    class="flex min-h-0 flex-1 flex-col-reverse overflow-y-auto overscroll-contain rounded-t-panel bg-page focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-accent"
  >
    <ol class="flex shrink-0 flex-col gap-3 p-3 sm:p-5 md:px-6">
      <li v-for="(message, index) in messages" :key="index" class="min-w-0">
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
  </div>
</template>
