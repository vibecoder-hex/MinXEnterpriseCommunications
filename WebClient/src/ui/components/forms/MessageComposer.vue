<script setup lang="ts">
import { computed, useId, useTemplateRef } from 'vue'

import PrimaryButton from '@/ui/components/buttons/PrimaryButton.vue'
import ClientIcon from '@/ui/components/ClientIcon.vue'

const props = defineProps<{
    error: string
    isSubmitting: boolean
}>()

const emit = defineEmits<{
    edit: []
    submit: [message: string]
}>()

const draft = defineModel<string>({ required: true })
const attachments = useTemplateRef<HTMLDetailsElement>('attachments')
const messageId = useId()
const errorId = `${messageId}-error`
const isSendDisabled = computed(() => props.isSubmitting || !draft.value.trim())

function submit() {
    if (isSendDisabled.value) return

    closeAttachments()
    emit('submit', draft.value.trim())
}

function handleEnter(event: KeyboardEvent) {
    if (event.shiftKey || event.isComposing) return

    event.preventDefault()
    submit()
}

function closeAttachments() {
    if (attachments.value) attachments.value.open = false
}
</script>

<template>
    <form
        class="shrink-0 px-3 pt-3 pb-[calc(0.75rem+env(safe-area-inset-bottom))] sm:px-5 sm:pt-4 sm:pb-[calc(1rem+env(safe-area-inset-bottom))]"
        @submit.prevent="submit"
    >
        <label :for="messageId" class="sr-only">Сообщение</label>
        <div class="flex items-end gap-2 sm:gap-3">
            <details
                ref="attachments"
                class="relative shrink-0"
                @focusout="closeAttachments"
                @keydown.esc.stop="closeAttachments"
            >
                <summary
                    aria-label="Прикрепить файл"
                    title="Прикрепить файл"
                    class="grid size-12 cursor-pointer list-none place-items-center rounded-control border border-line bg-subtle text-ink transition-colors hover:bg-action focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent [&::-webkit-details-marker]:hidden"
                >
                    <ClientIcon name="attachment" class="size-5" />
                </summary>
                <div
                    class="absolute bottom-full left-0 z-10 mb-2 w-52 rounded-panel border border-line/30 bg-surface p-2 shadow-lg"
                >
                    <ul aria-label="Типы вложений">
                        <li>
                            <button
                                type="button"
                                disabled
                                class="flex min-h-11 w-full cursor-not-allowed items-center gap-2 rounded-control px-2 text-sm text-ink/75"
                            >
                                <ClientIcon name="media" class="size-5 shrink-0" />
                                Фото и видео
                            </button>
                        </li>
                        <li>
                            <button
                                type="button"
                                disabled
                                class="flex min-h-11 w-full cursor-not-allowed items-center gap-2 rounded-control px-2 text-sm text-ink/75"
                            >
                                <ClientIcon name="document" class="size-5 shrink-0" />
                                Документы
                            </button>
                        </li>
                    </ul>
                    <p class="border-t border-line/30 px-2 pt-2 pb-1 text-xs text-muted">
                        Загрузка файлов пока недоступна.
                    </p>
                </div>
            </details>

            <div
                class="flex min-w-0 flex-1 rounded-control border bg-page focus-within:border-accent focus-within:ring-2 focus-within:ring-accent/25"
                :class="error ? 'border-error' : 'border-line'"
            >
                <textarea
                    :id="messageId"
                    v-model="draft"
                    rows="1"
                    placeholder="Введите текст"
                    :aria-invalid="error ? true : undefined"
                    :aria-describedby="error ? errorId : undefined"
                    class="field-sizing-content max-h-24 min-h-[2.875rem] w-full resize-none rounded-control px-4 py-3 text-sm leading-5 outline-none placeholder:text-ink/65 disabled:cursor-not-allowed"
                    @input="emit('edit')"
                    @keydown.enter="handleEnter"
                ></textarea>
            </div>

            <PrimaryButton
                type="submit"
                aria-label="Отправить сообщение"
                :disabled="isSendDisabled"
                :aria-busy="isSubmitting"
                class="flex shrink-0 items-center justify-center gap-2 max-sm:max-w-12 max-sm:px-0! sm:w-auto disabled:cursor-not-allowed disabled:opacity-70"
            >
                <ClientIcon name="send" class="size-5 shrink-0" />
                <span class="sr-only sm:not-sr-only">Отправить</span>
            </PrimaryButton>
        </div>
        <p v-if="error" :id="errorId" role="alert" class="mt-2 text-sm font-medium text-error">
            {{ error }}
        </p>
    </form>
</template>
