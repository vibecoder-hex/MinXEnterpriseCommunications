<script setup lang="ts">
import { useTemplateRef } from 'vue'

import { UserStatus } from '@/domain/enums/user'
import type { ChatMemberDto } from '@/domain/models/chat-dto'
import ClientIcon from '@/ui/components/ClientIcon.vue'

defineProps<{
    members: ChatMemberDto[]
    disabled: boolean
}>()

const emit = defineEmits<{
    openChat: [username: string]
}>()

const details = useTemplateRef<HTMLDetailsElement>('details')
const summary = useTemplateRef<HTMLElement>('summary')
const statuses = {
    [UserStatus.Online]: 'В сети',
    [UserStatus.Offline]: 'Не в сети',
    [UserStatus.Blocked]: 'Заблокирован',
}

function closeMembers(event: FocusEvent) {
    if (!details.value) return
    if (event.relatedTarget instanceof Node && details.value.contains(event.relatedTarget)) return
    details.value.open = false
}

function collapseMembers() {
    if (details.value) details.value.open = false
    summary.value?.focus()
}

function openChat(username: string) {
    collapseMembers()
    emit('openChat', username)
}
</script>

<template>
    <details
        ref="details"
        class="group/members"
        @focusout="closeMembers"
        @keydown.esc.stop="collapseMembers"
    >
        <summary
            ref="summary"
            class="flex w-fit max-w-full cursor-pointer list-none items-center gap-1 rounded-control py-1 text-sm text-muted hover:bg-subtle focus-visible:outline-2 focus-visible:outline-accent sm:-ml-2 sm:px-2 [&::-webkit-details-marker]:hidden"
        >
            <span class="wrap-anywhere">Участники · {{ members.length }}</span>
            <ClientIcon
                name="chevron-left"
                class="size-4 shrink-0 -rotate-90 group-open/members:rotate-90"
            />
        </summary>
        <div
            class="absolute inset-x-4 top-full z-20 mt-2 max-h-[min(24rem,55dvh)] overflow-y-auto overscroll-contain rounded-panel border border-line/30 bg-surface shadow-lg sm:right-auto sm:left-33 sm:w-80 md:left-26"
        >
            <button
                type="button"
                disabled
                title="Добавление участников в разработке"
                class="flex w-full cursor-not-allowed items-center gap-3 border-b border-line/30 px-4 py-3 text-sm font-semibold opacity-60"
            >
                <span
                    aria-hidden="true"
                    class="grid size-10 place-items-center rounded-full bg-subtle text-xl"
                    >+</span
                >
                Добавить участника
            </button>
            <ul aria-label="Участники чата" class="divide-y divide-line/30">
                <li v-for="member in members" :key="member.userUuid">
                    <button
                        type="button"
                        :disabled="disabled || member.isMe"
                        :aria-label="member.isMe ? undefined : `Написать ${member.username}`"
                        class="flex w-full items-center gap-3 px-4 py-3 text-left transition-colors enabled:cursor-pointer enabled:hover:bg-subtle focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-accent"
                        @click="openChat(member.username)"
                    >
                        <span
                            aria-hidden="true"
                            class="grid size-10 shrink-0 place-items-center rounded-full bg-subtle text-sm font-semibold text-accent"
                        >
                            {{ member.username.charAt(0).toUpperCase() }}
                        </span>
                        <span class="min-w-0 flex-1">
                            <span class="block font-semibold wrap-anywhere">{{ member.username }}</span>
                            <span class="block text-sm text-muted">{{ statuses[member.status] }}</span>
                        </span>
                        <span v-if="member.isMe" class="text-sm text-muted">Вы</span>
                        <ClientIcon v-else name="chats" class="size-5 shrink-0 text-muted" />
                    </button>
                </li>
            </ul>
        </div>
    </details>
</template>
