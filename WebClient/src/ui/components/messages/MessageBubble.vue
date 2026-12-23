<script setup lang="ts">
import type { ChatMessage } from '@/domain/models/chat'

defineProps<{
    message: ChatMessage
    timeLabel: string
    showSender: boolean
}>()
</script>

<template>
    <div
        class="flex w-fit max-w-[88%] flex-col gap-1 rounded-panel px-3.5 py-2 text-sm sm:max-w-[74%] sm:px-4"
        :class="
            message.senderName ? 'rounded-bl-sm bg-subtle' : 'ml-auto rounded-br-sm bg-message-outgoing'
        "
    >
        <p v-if="showSender && message.senderName" class="text-xs font-semibold wrap-anywhere">
            {{ message.senderName }}
        </p>
        <span v-else class="sr-only">{{ message.senderName ?? 'Вы' }}</span>
        <p class="leading-6 wrap-anywhere whitespace-pre-wrap">{{ message.text }}</p>
        <time
            :datetime="message.sentAt.toISOString()"
            class="self-end text-xs text-ink/75 tabular-nums"
        >
            {{ timeLabel }}
        </time>
    </div>
</template>
