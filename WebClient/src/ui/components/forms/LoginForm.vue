<script setup lang="ts">
import { ref } from 'vue'

import type { LoginDto } from '@/domain/models/login-dto'
import PrimaryButton from '@/ui/components/buttons/PrimaryButton.vue'
import LoginField from '@/ui/components/fields/LoginField.vue'

defineProps<{
    error: string
    isSubmitting: boolean
}>()

const emit = defineEmits<{
    edit: []
    submit: [credentials: LoginDto]
}>()

const username = ref('')
const password = ref('')
const showPassword = ref(false)

function submit() {
    emit('submit', { username: username.value.trim(), password: password.value })
}
</script>

<template>
    <form @input="emit('edit')" @submit.prevent="submit">
        <fieldset :disabled="isSubmitting" class="min-w-0 space-y-5">
            <LoginField
                id="username"
                v-model="username"
                label="Логин"
                type="text"
                autocomplete="username"
                :error-id="error ? 'login-error' : undefined"
            />
            <LoginField
                id="password"
                v-model="password"
                label="Пароль"
                :type="showPassword ? 'text' : 'password'"
                autocomplete="current-password"
                :error-id="error ? 'login-error' : undefined"
            >
                <button
                    type="button"
                    aria-controls="password"
                    class="m-1 cursor-pointer rounded-control bg-subtle px-3 text-sm font-medium text-ink hover:bg-action focus-visible:outline-2 focus-visible:outline-accent"
                    @click="showPassword = !showPassword"
                >
                    {{ showPassword ? 'Скрыть' : 'Показать' }}
                </button>
            </LoginField>
            <p v-if="error" id="login-error" role="alert" class="text-sm font-medium text-error">
                {{ error }}
            </p>
            <PrimaryButton type="submit" class="disabled:cursor-wait disabled:opacity-70">
                {{ isSubmitting ? 'Выполняется вход…' : 'Войти' }}
            </PrimaryButton>
        </fieldset>
    </form>
</template>
