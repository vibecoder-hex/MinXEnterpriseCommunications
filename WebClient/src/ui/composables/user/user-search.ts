import { ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import type { UserSearchItemDto } from '@/domain/models/user-search-item-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { searchUsersByUsername } from '@/infrastructure/http/requests/user-requests'
import { endSession, getToken } from '@/infrastructure/session'

export function useUserSearch() {
    return new UserSearch()
}

class UserSearch {
    private readonly router = useRouter()
    readonly query = ref('')
    readonly users = ref<UserSearchItemDto[]>([])
    readonly isLoading = ref(false)
    readonly error = ref('')

    constructor() {
        watch(
            () => this.query.value.trim(),
            (username, _previousUsername, onCleanup) => {
                this.users.value = []
                this.error.value = ''
                this.isLoading.value = Boolean(username)
                if (!username) return

                const request = new AbortController()
                const timeout = window.setTimeout(() => void this.loadUsers(username, request.signal), 250)

                onCleanup(() => {
                    window.clearTimeout(timeout)
                    request.abort()
                })
            },
        )
    }

    private async loadUsers(username: string, signal: AbortSignal) {
        try {
            const matches = await searchUsersByUsername(username, getToken(), signal)
            if (!signal.aborted) this.users.value = matches
        } catch (requestError) {
            if (signal.aborted) return

            if (
                requestError instanceof HttpError &&
                requestError.status === HttpStatusCode.Unauthorized
            ) {
                endSession()
                await this.router.replace({ path: '/login', query: { expired: '1' } })
                return
            }

            this.error.value = 'Не удалось найти пользователей. Попробуйте ещё раз.'
        } finally {
            if (!signal.aborted) this.isLoading.value = false
        }
    }
}
