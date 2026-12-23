<script setup lang="ts">
import { nextTick, ref, useTemplateRef } from 'vue'
import { RouterLink, useRouter } from 'vue-router'

import type { AddUserDto } from '@/domain/models/add-user-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { registerUser } from '@/infrastructure/http/requests/user-requests'
import { startSession } from '@/infrastructure/session'
import LoginBrandPanel from '@/ui/components/LoginBrandPanel.vue'
import RegisterForm from '@/ui/components/forms/RegisterForm.vue'

const router = useRouter()
const isRegistered = ref(false)
const error = ref('')
const fieldErrors = ref<Partial<Record<keyof AddUserDto, string>>>({})
const isSubmitting = ref(false)
const heading = useTemplateRef<HTMLHeadingElement>('heading')

const validationMessages = {
    username: 'Введите логин длиной до 256 символов.',
    password: 'Пароль должен содержать не менее 8 символов.',
    phoneNumber: 'Введите от 7 до 15 цифр. В начале можно поставить +.',
    email: 'Введите адрес электронной почты длиной до 512 символов.',
}

function clearError(field: keyof AddUserDto) {
    error.value = ''
    delete fieldErrors.value[field]
}

async function register(user: AddUserDto) {
    if (isSubmitting.value) return

    error.value = ''
    fieldErrors.value = {}

    if (!user.username || user.username.length > 256)
        fieldErrors.value.username = validationMessages.username
    if (!user.password.trim() || user.password.length < 8)
        fieldErrors.value.password = validationMessages.password
    if (!/^\+?[0-9]{7,15}$/.test(user.phoneNumber))
        fieldErrors.value.phoneNumber = validationMessages.phoneNumber
    if (
        user.email &&
        (user.email.length > 512 || !/^[^\s@]+@[^\s@.]+(?:\.[^\s@.]+)+$/.test(user.email))
    )
        fieldErrors.value.email = validationMessages.email

    if (Object.keys(fieldErrors.value).length) return

    isSubmitting.value = true

    try {
        if (!(await registerUser(user))) {
            error.value = 'Сервер вернул некорректный ответ.'
            return
        }

        // После 201 сохраняем состояние созданного аккаунта на случай сбоя автоматического входа.
        isRegistered.value = true
        const signedIn = await startSession(user).catch(() => false)
        if (signedIn) {
            await router.replace('/chats')
            return
        }
    } catch (requestError) {
        const httpError = requestError instanceof HttpError ? requestError : undefined

        if (httpError?.status === HttpStatusCode.Conflict) {
            fieldErrors.value.username = 'Этот логин уже занят.'
        } else if (httpError?.status === HttpStatusCode.BadRequest) {
            const data = (httpError.data ?? {}) as {
                errors?: Record<string, string[]>
                error?: { error?: string }
            }

            // Поддерживаем ключи ошибок в PascalCase и camelCase.
            for (const field of Object.keys(validationMessages) as (keyof AddUserDto)[]) {
                const name = field.charAt(0).toUpperCase() + field.slice(1)
                if (data.errors?.[name]?.length || data.errors?.[field]?.length)
                    fieldErrors.value[field] = validationMessages[field]
            }

            // Сервис возвращает ошибку пароля отдельно от ошибок модели.
            if (typeof data.error?.error === 'string')
                fieldErrors.value.password = validationMessages.password
            if (!Object.keys(fieldErrors.value).length)
                error.value = 'Проверьте данные в форме и попробуйте ещё раз.'
        } else {
            error.value = 'Не удалось зарегистрироваться. Попробуйте ещё раз.'
        }
        return
    } finally {
        isSubmitting.value = false
    }

    // Ждём обновления заголовка «Аккаунт создан» перед переносом фокуса.
    await nextTick()
    heading.value?.focus()
}
</script>

<template>
    <div class="min-h-dvh lg:grid lg:grid-cols-[minmax(0,5fr)_minmax(0,7fr)] lg:p-4">
        <LoginBrandPanel />

        <main class="flex items-center justify-center px-6 py-12 sm:px-10 lg:py-16">
            <section aria-labelledby="register-heading" class="w-full max-w-100">
                <h1
                    id="register-heading"
                    ref="heading"
                    tabindex="-1"
                    class="text-3xl font-bold tracking-tight focus:outline-none sm:text-4xl"
                >
                    {{ isRegistered ? 'Аккаунт создан' : 'Регистрация в MinX' }}
                </h1>
                <RegisterForm
                    v-if="!isRegistered"
                    class="mt-8"
                    :error="error"
                    :field-errors="fieldErrors"
                    :is-submitting="isSubmitting"
                    @edit="clearError"
                    @submit="register"
                />
                <p v-if="isRegistered" role="status" class="mt-6 text-sm text-muted">
                    {{
                        isSubmitting
                            ? 'Выполняется вход…'
                            : 'Не удалось войти автоматически. Войдите с созданным логином и паролем.'
                    }}
                </p>
                <p v-if="!isRegistered || !isSubmitting" class="mt-6 text-sm text-muted">
                    <template v-if="!isRegistered">Уже есть аккаунт? </template>
                    <RouterLink
                        to="/login"
                        class="rounded-sm font-semibold text-accent underline-offset-4 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                    >
                        Войти
                    </RouterLink>
                </p>
            </section>
        </main>
    </div>
</template>
