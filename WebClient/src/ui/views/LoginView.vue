<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import type { LoginDto } from '@/domain/models/login-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { startSession } from '@/infrastructure/session'
import LoginBrandPanel from '@/ui/components/LoginBrandPanel.vue'
import LoginForm from '@/ui/components/forms/LoginForm.vue'

const router = useRouter()
const route = useRoute()
const error = ref('')
const isSubmitting = ref(false)

async function login(credentials: LoginDto) {
    if (isSubmitting.value) return

    error.value = ''
    isSubmitting.value = true

    try {
        if (!(await startSession(credentials))) {
            error.value = 'Сервер вернул некорректный ответ.'
            return
        }

        // Возвращаем пользователя к исходному адресу вместе с параметрами и якорем.
        await router.replace(route.redirectedFrom?.fullPath || '/chats')
    } catch (requestError) {
        const status = requestError instanceof HttpError ? requestError.status : undefined
        error.value =
            status === HttpStatusCode.BadRequest || status === HttpStatusCode.NotFound
                ? 'Неверный логин или пароль.'
                : 'Не удалось войти. Попробуйте ещё раз.'
    } finally {
        isSubmitting.value = false
    }
}
</script>

<template>
    <div class="min-h-dvh lg:grid lg:grid-cols-[minmax(0,5fr)_minmax(0,7fr)] lg:p-4">
        <LoginBrandPanel />

        <main class="flex items-center justify-center px-6 py-12 sm:px-10 lg:py-16">
            <section aria-labelledby="login-heading" class="w-full max-w-100">
                <h1 id="login-heading" class="text-3xl font-bold tracking-tight sm:text-4xl">
                    Вход в MinX
                </h1>
                <p v-if="route.query.expired" role="status" class="mt-4 text-sm text-muted">
                    Сессия завершена. Войдите снова.
                </p>
                <LoginForm
                    class="mt-8"
                    :error="error"
                    :is-submitting="isSubmitting"
                    @edit="error = ''"
                    @submit="login"
                />
                <p class="mt-6 text-sm text-muted">
                    Нет аккаунта?
                    <RouterLink
                        to="/register"
                        class="rounded-sm font-semibold text-accent underline-offset-4 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                    >
                        Зарегистрироваться
                    </RouterLink>
                </p>
            </section>
        </main>
    </div>
</template>
