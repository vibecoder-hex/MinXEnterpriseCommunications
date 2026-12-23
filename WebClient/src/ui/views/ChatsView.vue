<script setup lang="ts">
import { RouterLink } from 'vue-router'

import ClientIcon from '@/ui/components/ClientIcon.vue'
import MessageComposer from '@/ui/components/forms/MessageComposer.vue'
import ChatList from '@/ui/components/lists/ChatList.vue'
import ChatMemberList from '@/ui/components/lists/ChatMemberList.vue'
import ChatHistory from '@/ui/components/messages/ChatHistory.vue'
import { useChatSession } from '@/ui/composables/chat/chat-session'
import EmptySectionView from './EmptySectionView.vue'

const {
    chats,
    selectedChat,
    openChat,
    opening,
    chatError,
    sendMessage,
    removeChat,
    connectionError,
    isLoading,
    listError,
    loadChats,
    loadHistory,
} = useChatSession()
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
            class="relative flex shrink-0 items-center gap-2 px-4 sm:gap-3 sm:px-7 md:pr-20 md:pl-0 lg:pr-25"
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
            <div class="min-w-0 flex-1">
                <h1
                    id="chat-heading"
                    tabindex="-1"
                    class="text-xl font-bold tracking-tight wrap-anywhere focus:outline-none sm:text-2xl md:text-3xl"
                >
                    {{ selectedChat.title }}
                </h1>
                <ChatMemberList
                    v-if="selectedChat.members"
                    :key="selectedChat.id"
                    :members="selectedChat.members"
                    :disabled="opening || selectedChat.isDeleting"
                    @open-chat="openChat"
                />
                <p v-else class="mt-0.5 text-sm wrap-anywhere text-muted">
                    {{ selectedChat.recipientUsername ? `@${selectedChat.recipientUsername}` : 'Групповой чат' }}
                </p>
            </div>
            <button
                type="button"
                :disabled="opening || selectedChat.isDeleting || selectedChat.isSubmitting"
                class="grid size-11 shrink-0 cursor-pointer place-items-center rounded-control text-error hover:bg-subtle focus-visible:outline-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
                :aria-label="selectedChat.recipientUsername ? 'Удалить чат' : 'Выйти из группы'"
                :title="selectedChat.recipientUsername ? 'Удалить чат' : 'Выйти из группы'"
                @click="removeChat(selectedChat)"
            >
                <ClientIcon :name="selectedChat.recipientUsername ? 'trash' : 'logout'" class="size-5" />
            </button>
        </header>
        <p v-if="opening" role="status" class="px-4 text-sm text-muted">Открываем чат…</p>
        <p v-if="chatError" role="alert" class="px-4 text-sm text-error">{{ chatError }}</p>
        <p v-if="selectedChat.deleteError" role="alert" class="px-4 text-sm text-error">
            {{ selectedChat.deleteError }}
        </p>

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
                :is-submitting="selectedChat.isSubmitting || selectedChat.isDeleting"
                @edit="selectedChat.error = ''"
                @submit="sendMessage"
            />
        </div>
    </section>
    <p v-else-if="isLoading && !chats.length" role="status" class="text-muted">Загружаем чаты…</p>
    <ChatList v-else-if="chats.length" :chats="chats" />
    <EmptySectionView v-else-if="!listError" icon="chats" heading="Чатов пока нет" />
</template>
