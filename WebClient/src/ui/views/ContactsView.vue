<script setup lang="ts">
import { ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import { privateChatIdPrefix } from '@/domain/models/chat'
import type { UserSearchItemDto } from '@/domain/models/user-search-item-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { searchUsersByUsername } from '@/infrastructure/http/requests/user-requests'
import { endSession, getToken } from '@/infrastructure/session'
import UserSearchField from '@/ui/components/fields/UserSearchField.vue'

const router = useRouter()
const query = ref('')
const users = ref<UserSearchItemDto[]>([])
const isLoading = ref(false)
const error = ref('')

watch(
  () => query.value.trim(),
  (username, _previousUsername, onCleanup) => {
    users.value = []
    error.value = ''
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

function openPrivateChat(user: UserSearchItemDto) {
  return router.push({ path: '/chats', query: { chat: `${privateChatIdPrefix}${user.username}` } })
}
</script>

<template>
  <section class="max-w-2xl rounded-panel border border-line/30 bg-surface p-4 sm:p-6">
    <UserSearchField
      v-model="query"
      :users="users"
      :is-loading="isLoading"
      :error="error"
      @select="openPrivateChat"
    />
  </section>
</template>
