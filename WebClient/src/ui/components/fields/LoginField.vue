<script setup lang="ts">
withDefaults(
    defineProps<{
        id: string
        label: string
        type: 'text' | 'password' | 'tel' | 'email'
        autocomplete: 'username' | 'current-password' | 'new-password' | 'tel' | 'email'
        error?: string
        // Позволяет связать поле с общим сообщением об ошибке формы.
        errorId?: string
        required?: boolean
        minlength?: number
        maxlength?: number
        pattern?: string
    }>(),
    { required: true },
)

const value = defineModel<string>({ required: true })
</script>

<template>
    <div>
        <label :for="id" class="mb-2 block text-sm font-semibold">{{ label }}</label>
        <div
            class="flex rounded-control border bg-surface focus-within:border-accent focus-within:ring-2 focus-within:ring-accent/25"
            :class="error || errorId ? 'border-error' : 'border-line'"
        >
            <input
                :id="id"
                v-model="value"
                :name="id"
                :type="type"
                :autocomplete="autocomplete"
                :aria-invalid="error || errorId ? true : undefined"
                :aria-describedby="error ? `${id}-error` : errorId"
                autocapitalize="none"
                :spellcheck="false"
                :required="required"
                :minlength="minlength"
                :maxlength="maxlength"
                :pattern="pattern"
                class="min-h-12 min-w-0 flex-1 rounded-control px-4 outline-none"
            />
            <slot />
        </div>
        <p v-if="error" :id="`${id}-error`" role="alert" class="mt-2 text-sm font-medium text-error">
            {{ error }}
        </p>
    </div>
</template>
