<script setup lang="ts">
import { UserStatus } from '@/domain/enums/user'
import type { ContactDto } from '@/domain/models/contact-dto'
import ClientIcon from '@/ui/components/ClientIcon.vue'

defineProps<{
    contacts: ContactDto[]
    disabled: boolean
}>()

const emit = defineEmits<{
    openChat: [username: string]
    deleteContact: [contactUuid: string, username: string]
}>()

const statuses = {
    [UserStatus.Online]: 'В сети',
    [UserStatus.Offline]: 'Не в сети',
    [UserStatus.Blocked]: 'Заблокирован',
}
</script>

<template>
    <ul
        aria-label="Список контактов"
        class="divide-y divide-line/30 overflow-hidden rounded-panel border border-line/30 bg-surface"
    >
        <li v-for="{ contactUuid, user } in contacts" :key="contactUuid" class="flex items-center">
            <button
                type="button"
                :disabled="disabled"
                :aria-label="`Написать ${user.username}`"
                class="flex min-w-0 flex-1 cursor-pointer items-center gap-3 px-4 py-4 text-left transition-colors hover:bg-subtle focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-accent sm:gap-4 sm:px-6"
                @click="emit('openChat', user.username)"
            >
                <span
                    aria-hidden="true"
                    class="grid size-11 shrink-0 place-items-center rounded-full bg-subtle text-sm font-semibold text-accent sm:size-12"
                >
                    {{ user.username.charAt(0).toUpperCase() }}
                </span>
                <span class="min-w-0 flex-1">
                    <span class="block truncate font-semibold">{{ user.username }}</span>
                    <span class="mt-1 block truncate text-sm text-muted">
                        {{ statuses[user.status] }} · {{ user.phoneNumber }}
                    </span>
                </span>
                <ClientIcon name="chats" class="size-5 shrink-0 text-muted" />
            </button>
            <button
                type="button"
                :disabled="disabled"
                :aria-label="`Удалить ${user.username} из контактов`"
                title="Удалить контакт"
                class="mr-2 grid size-11 shrink-0 cursor-pointer place-items-center rounded-control text-error hover:bg-subtle focus-visible:outline-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60 sm:mr-4"
                @click="emit('deleteContact', contactUuid, user.username)"
            >
                <ClientIcon name="trash" class="size-5" />
            </button>
        </li>
    </ul>
</template>
