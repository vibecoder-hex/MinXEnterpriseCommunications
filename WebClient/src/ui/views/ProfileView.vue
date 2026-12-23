<script setup lang="ts">
import { onMounted, onUnmounted, ref } from 'vue'
import { useRouter } from 'vue-router'

import { UserRole } from '@/domain/enums/user'
import type { UserProfileDto } from '@/domain/models/user-profile-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { getProfile } from '@/infrastructure/http/requests/user-requests'
import { endSession, getToken } from '@/infrastructure/session'
import PrimaryButton from '@/ui/components/buttons/PrimaryButton.vue'
import ClientIcon from '@/ui/components/ClientIcon.vue'

const router = useRouter()
const profile = ref<UserProfileDto>()
const error = ref('')
const isLoading = ref(true)
const avatarFailed = ref(false)
const request = new AbortController()

async function loadProfile() {
    error.value = ''
    isLoading.value = true

    try {
        profile.value = await getProfile(getToken(), request.signal)
    } catch (requestError) {
        if (request.signal.aborted) return

        const status = requestError instanceof HttpError ? requestError.status : undefined
        if (status === HttpStatusCode.Unauthorized) {
            endSession()
            await router.replace({ path: '/login', query: { expired: '1' } })
            return
        }

        error.value =
            status === HttpStatusCode.NotFound ? 'Профиль не найден.' : 'Не удалось загрузить профиль.'
    } finally {
        isLoading.value = false
    }
}

function logout() {
    request.abort()
    endSession()
    router.replace('/login')
}

onMounted(loadProfile)
// При уходе со страницы отменяем запрос, чтобы его ответ не повлиял на навигацию.
onUnmounted(() => request.abort())
</script>

<template>
    <div
        v-if="isLoading"
        role="status"
        class="rounded-panel border border-line/30 bg-surface p-6 text-muted"
    >
        Загружаем профиль…
    </div>
    <div v-else-if="error" class="rounded-panel border border-line/30 bg-surface p-6">
        <p role="alert" class="font-medium text-error">{{ error }}</p>
        <PrimaryButton type="button" class="mt-4 sm:w-auto" @click="loadProfile"
            >Повторить</PrimaryButton
        >
    </div>
    <article
        v-else-if="profile"
        class="overflow-hidden rounded-panel border border-line/30 bg-surface"
    >
        <div aria-hidden="true" class="profile-cover relative h-24 overflow-hidden bg-subtle sm:h-32">
            <div
                class="absolute -top-32 -right-10 size-72 rounded-full border border-line/25 sm:right-6"
            ></div>
            <div
                class="absolute -top-24 -right-2 size-56 rounded-full border border-line/25 sm:right-14"
            ></div>
        </div>
        <div class="px-5 pb-7 sm:px-8 sm:pb-8">
            <div
                class="relative -mt-9 mb-4 grid size-20 place-items-center overflow-hidden rounded-full border-4 border-surface bg-subtle text-3xl font-semibold text-accent sm:-mt-11 sm:size-24"
            >
                <img
                    v-if="profile.mediaUrl && !avatarFailed"
                    :src="profile.mediaUrl"
                    alt=""
                    class="size-full object-cover"
                    @error="avatarFailed = true"
                />
                <span v-else aria-hidden="true">{{ profile.username.charAt(0).toUpperCase() }}</span>
            </div>
            <h2 class="text-2xl font-bold tracking-tight wrap-anywhere sm:text-3xl">
                {{ profile.username }}
            </h2>
            <p class="mt-1 text-sm text-muted">
                {{ profile.role === UserRole.Admin ? 'Администратор' : 'Пользователь' }}
            </p>

            <h3 class="mt-7 border-t border-line/30 pt-6 font-semibold">Контактные данные</h3>
            <dl class="mt-4 grid gap-5 sm:grid-cols-2">
                <div>
                    <dt class="text-sm text-muted">Электронная почта</dt>
                    <dd class="mt-1 font-medium wrap-anywhere">{{ profile.email || 'Не указана' }}</dd>
                </div>
                <div>
                    <dt class="text-sm text-muted">Номер телефона</dt>
                    <dd class="mt-1 font-medium wrap-anywhere">{{ profile.phoneNumber }}</dd>
                </div>
            </dl>
        </div>
    </article>
    <button
        type="button"
        class="mt-4 flex min-h-11 cursor-pointer items-center gap-2 rounded-control bg-subtle px-3 text-sm font-medium text-ink hover:bg-action focus-visible:outline-2 focus-visible:outline-accent"
        @click="logout"
    >
        <ClientIcon name="logout" class="size-5" />
        Выйти
    </button>
</template>

<style scoped>
.profile-cover {
    background-image:
        radial-gradient(
            circle,
            color-mix(in srgb, var(--color-line) 24%, transparent) 1px,
            transparent 1px
        ),
        linear-gradient(110deg, var(--color-subtle), var(--color-action));
    background-size:
        18px 18px,
        auto;
}
</style>
