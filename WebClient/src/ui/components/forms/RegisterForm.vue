<script setup lang="ts">
import { ref } from 'vue'

import type { AddUserDto } from '@/domain/models/add-user-dto'
import PrimaryButton from '@/ui/components/buttons/PrimaryButton.vue'
import LoginField from '@/ui/components/fields/LoginField.vue'

defineProps<{
    error: string
    fieldErrors: Partial<Record<keyof AddUserDto, string>>
    isSubmitting: boolean
}>()

const emit = defineEmits<{
    edit: [field: keyof AddUserDto]
    submit: [user: AddUserDto]
}>()

const username = ref('')
const password = ref('')
const phoneNumber = ref('')
const email = ref('')

function submit() {
    emit('submit', {
        username: username.value.trim(),
        password: password.value,
        phoneNumber: phoneNumber.value.trim(),
        email: email.value.trim() || null,
    })
}
</script>

<template>
    <form novalidate @submit.prevent="submit">
        <fieldset :disabled="isSubmitting" class="min-w-0 space-y-5">
            <LoginField
                id="username"
                v-model="username"
                label="Логин"
                type="text"
                autocomplete="username"
                :maxlength="256"
                pattern=".*\S.*"
                :error="fieldErrors.username"
                @update:model-value="emit('edit', 'username')"
            />
            <LoginField
                id="password"
                v-model="password"
                label="Пароль (от 8 символов)"
                type="password"
                autocomplete="new-password"
                :minlength="8"
                :error="fieldErrors.password"
                @update:model-value="emit('edit', 'password')"
            />
            <LoginField
                id="phoneNumber"
                v-model="phoneNumber"
                label="Номер телефона"
                type="tel"
                autocomplete="tel"
                :maxlength="16"
                :error="fieldErrors.phoneNumber"
                @update:model-value="emit('edit', 'phoneNumber')"
            />
            <LoginField
                id="email"
                v-model="email"
                label="Электронная почта (необязательно)"
                type="email"
                autocomplete="email"
                :maxlength="512"
                :required="false"
                :error="fieldErrors.email"
                @update:model-value="emit('edit', 'email')"
            />
            <p v-if="error" id="register-error" role="alert" class="text-sm font-medium text-error">
                {{ error }}
            </p>
            <PrimaryButton type="submit" class="disabled:cursor-wait disabled:opacity-70">
                {{ isSubmitting ? 'Создаём аккаунт…' : 'Зарегистрироваться' }}
            </PrimaryButton>
        </fieldset>
    </form>
</template>
