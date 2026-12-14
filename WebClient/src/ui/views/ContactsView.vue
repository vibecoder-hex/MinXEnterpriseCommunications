<script setup lang="ts">
import { onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import type { UserSearchItemDto } from '@/domain/models/user-search-item-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { openPrivateChat } from '@/infrastructure/http/requests/chat-requests'
import { searchUsersByUsername } from '@/infrastructure/http/requests/user-requests'
import { endSession, getToken } from '@/infrastructure/session'
import UserSearchField from '@/ui/components/fields/UserSearchField.vue'
import { useChatSession } from './chat-session'

const router = useRouter()
const query = ref('')
const users = ref<UserSearchItemDto[]>([])
const isLoading = ref(false)
const error = ref('')
const { loadChats } = useChatSession()
const opening = ref(false)
const chatError = ref('')
const request = new AbortController()

onUnmounted(() => request.abort())

watch(
  () => query.value.trim(),
  (username, _previousUsername, onCleanup) => {
    users.value = []
    error.value = ''
    chatError.value = ''
    isLoading.value = Boolean(username)
    if (!username) return

    const request = new AbortController()
    const timeout = window.setTimeout(() => void loadUsers(username, request.signal), 250)

    onCleanup(() => {
      window.clearTimeout(timeout)
      request.abort()
    })
  },
)

async function loadUsers(username: string, signal: AbortSignal) {
  try {
    const matches = await searchUsersByUsername(username, getToken(), signal)
    if (!signal.aborted) users.value = matches
  } catch (requestError) {
    if (signal.aborted) return

    if (requestError instanceof HttpError && requestError.status === HttpStatusCode.Unauthorized) {
      endSession()
      await router.replace({ path: '/login', query: { expired: '1' } })
      return
    }

    error.value = 'Не удалось найти пользователей. Попробуйте ещё раз.'
  } finally {
    if (!signal.aborted) isLoading.value = false
  }
}

async function selectUser(user: UserSearchItemDto) {
  if (opening.value) return
  opening.value = true
  chatError.value = ''
  try {
    const chat = await openPrivateChat(user.username, getToken(), request.signal)
    if (request.signal.aborted) return
    void loadChats()
    await router.push({ path: '/chats', query: { chat: chat.chatUuid } })
  } catch (error) {
    if (request.signal.aborted) return
    if (error instanceof HttpError && error.status === HttpStatusCode.Unauthorized) {
      endSession()
      await router.replace({ path: '/login', query: { expired: '1' } })
      return
    }
    chatError.value =
      error instanceof HttpError && error.status === HttpStatusCode.BadRequest
        ? 'Нельзя открыть чат с самим собой.'
        : 'Не удалось открыть чат. Попробуйте ещё раз.'
  } finally {
    opening.value = false
  }
}
</script>

<template>
  <section class="max-w-2xl rounded-panel border border-line/30 bg-surface p-4 sm:p-6">
    <UserSearchField
      v-model="query"
      :users="users"
      :is-loading="isLoading"
      :error="error"
      @select="selectUser"
    />
    <p v-if="opening" role="status" class="mt-3 text-sm text-muted">Открываем чат…</p>
    <p v-if="chatError" role="alert" class="mt-3 text-sm text-error">{{ chatError }}</p>
  </section>
</template>
