import { ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import type { UserSearchItemDto } from '@/domain/models/user-search-item-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { searchUsersByUsername } from '@/infrastructure/http/requests/user-requests'
import { endSession, getToken } from '@/infrastructure/session'

export function useUserSearch() {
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

    return { query, users, isLoading, error }
}
