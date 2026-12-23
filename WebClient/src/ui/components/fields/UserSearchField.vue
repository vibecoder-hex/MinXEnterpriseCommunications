<script setup lang="ts">
import { computed, nextTick, ref, useId } from 'vue'

import type { UserSearchItemDto } from '@/domain/models/user-search-item-dto'

const props = defineProps<{
    users: UserSearchItemDto[]
    isLoading: boolean
    error: string
}>()
const emit = defineEmits<{
    select: [user: UserSearchItemDto]
}>()

const query = defineModel<string>({ required: true })
const id = useId()
const isOpen = ref(false)
const activeIndex = ref(-1)
const showSuggestions = computed(() => isOpen.value && Boolean(query.value.trim()))
const showResults = computed(() => showSuggestions.value && props.users.length > 0)
const activeUser = computed(() => props.users[activeIndex.value])
const value = computed({
    get: () => query.value,
    set: (username) => {
        query.value = username
        isOpen.value = true
        activeIndex.value = -1
    },
})

function closeSuggestions() {
    isOpen.value = false
    activeIndex.value = -1
}

function selectUser(user: UserSearchItemDto) {
    closeSuggestions()
    emit('select', user)
}

async function moveActiveOption(event: KeyboardEvent, direction: 1 | -1) {
    const count = props.users.length
    if (event.isComposing || !count) return

    event.preventDefault()
    isOpen.value = true
    const index = activeIndex.value < 0 && direction < 0 ? 0 : activeIndex.value
    activeIndex.value = (index + direction + count) % count

    await nextTick()
    if (activeUser.value) {
        document
            .getElementById(`${id}-${activeUser.value.userUuid}`)
            ?.scrollIntoView({ block: 'nearest' })
    }
}

function selectActiveUser(event: KeyboardEvent) {
    if (event.isComposing || !showResults.value || !activeUser.value) return

    event.preventDefault()
    selectUser(activeUser.value)
}
</script>

<template>
    <div class="relative">
        <label :for="id" class="mb-2 block text-sm font-semibold">Поиск пользователей</label>
        <input
            :id="id"
            v-model="value"
            type="text"
            role="combobox"
            aria-autocomplete="list"
            :aria-expanded="showResults"
            :aria-controls="showResults ? `${id}-results` : undefined"
            :aria-activedescendant="
                showResults && activeUser ? `${id}-${activeUser.userUuid}` : undefined
            "
            :aria-describedby="showSuggestions && error ? `${id}-error` : undefined"
            autocomplete="off"
            autocapitalize="none"
            :spellcheck="false"
            placeholder="Имя пользователя"
            class="min-h-12 w-full min-w-0 rounded-control border border-line bg-page px-4 outline-none placeholder:text-muted/65 focus:border-accent focus:ring-2 focus:ring-accent/25"
            @focus="isOpen = true"
            @click="isOpen = true"
            @blur="closeSuggestions"
            @keydown.down="moveActiveOption($event, 1)"
            @keydown.up="moveActiveOption($event, -1)"
            @keydown.esc="closeSuggestions"
            @keydown.enter="selectActiveUser"
        />

        <div
            v-if="showSuggestions"
            class="absolute inset-x-0 top-full z-10 mt-2 overflow-hidden rounded-panel border border-line bg-surface shadow-lg"
        >
            <ul
                v-if="showResults"
                :id="`${id}-results`"
                role="listbox"
                aria-label="Найденные пользователи"
                class="max-h-44 overflow-y-auto overscroll-contain p-1 sm:max-h-64"
            >
                <li
                    v-for="(user, index) in users"
                    :id="`${id}-${user.userUuid}`"
                    :key="user.userUuid"
                    role="option"
                    :aria-selected="index === activeIndex"
                    class="flex min-h-11 cursor-pointer items-center gap-3 rounded-panel px-3 py-1.5 hover:bg-action"
                    :class="{ 'bg-action': index === activeIndex }"
                    @mousedown.prevent
                    @click="selectUser(user)"
                >
                    <span
                        aria-hidden="true"
                        class="grid size-8 shrink-0 place-items-center rounded-control bg-subtle text-sm font-semibold"
                    >
                        {{ user.username.charAt(0).toUpperCase() }}
                    </span>
                    <span class="min-w-0 text-sm font-medium wrap-anywhere">{{ user.username }}</span>
                </li>
            </ul>
            <p v-else-if="error" :id="`${id}-error`" role="alert" class="px-4 py-3 text-sm text-error">
                {{ error }}
            </p>
            <p v-else role="status" class="px-4 py-3 text-sm text-muted">
                {{ isLoading ? 'Ищем пользователей…' : 'Пользователи не найдены.' }}
            </p>
        </div>
    </div>
</template>
