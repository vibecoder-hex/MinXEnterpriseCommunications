<script setup lang="ts">
import { computed, onUnmounted, ref } from 'vue'
import { useRouter } from 'vue-router'

import type { UserSearchItemDto } from '@/domain/models/user-search-item-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { endSession } from '@/infrastructure/session'
import PrimaryButton from '@/ui/components/buttons/PrimaryButton.vue'
import UserSearchField from '@/ui/components/fields/UserSearchField.vue'
import { useChatSession } from '@/ui/composables/chat/chat-session'
import { useUserSearch } from '@/ui/composables/user/user-search'

const { createGroupChat } = useChatSession()
const router = useRouter()
const { query, users, isLoading: searching, error: searchError } = useUserSearch()
const groupName = ref('')
const members = ref<UserSearchItemDto[]>([])
const creating = ref(false)
const groupError = ref('')
const request = new AbortController()
const availableUsers = computed(() =>
    users.value.filter((user) => !members.value.some((member) => member.userUuid === user.userUuid)),
)
const canCreate = computed(
    () => !creating.value && !!groupName.value.trim() && members.value.length > 0,
)

onUnmounted(() => request.abort())

function addMember(user: UserSearchItemDto) {
    members.value.push(user)
    query.value = ''
    groupError.value = ''
}

function removeMember(index: number) {
    members.value.splice(index, 1)
    groupError.value = ''
}

async function createGroup() {
    if (!canCreate.value) return
    creating.value = true
    groupError.value = ''

    try {
        await createGroupChat(
            groupName.value.trim(),
            members.value.map((member) => member.userUuid),
            request.signal,
        )
        if (request.signal.aborted) return

        groupName.value = ''
        members.value = []
        query.value = ''
    } catch (error) {
        if (request.signal.aborted) return
        if (error instanceof HttpError && error.status === HttpStatusCode.Unauthorized) {
            endSession()
            await router.replace({ path: '/login', query: { expired: '1' } })
            return
        }
        groupError.value =
            error instanceof HttpError && error.status === HttpStatusCode.BadRequest
                ? 'Проверьте название и выберите хотя бы одного пользователя кроме себя.'
                : 'Не удалось создать группу. Попробуйте ещё раз.'
    } finally {
        creating.value = false
    }
}
</script>

<template>
    <form
        class="rounded-panel border border-line/30 bg-surface p-4 sm:p-6"
        aria-labelledby="group-heading"
        @submit.prevent="createGroup"
    >
        <h2 id="group-heading" class="mb-4 text-lg font-semibold">Новая группа</h2>
        <fieldset
            :disabled="creating"
            :aria-describedby="groupError ? 'group-error' : undefined"
            class="grid min-w-0 gap-4 lg:grid-cols-[1fr_1fr_auto] lg:items-end"
        >
            <label class="min-w-0">
                <span class="mb-2 block text-sm font-semibold">Название группы</span>
                <input
                    v-model="groupName"
                    required
                    maxlength="256"
                    placeholder="Введите название"
                    class="min-h-12 w-full min-w-0 rounded-control border border-line bg-page px-4 outline-none placeholder:text-muted/65 focus:border-accent focus:ring-2 focus:ring-accent/25"
                    @input="groupError = ''"
                />
            </label>
            <UserSearchField
                v-model="query"
                class="min-w-0"
                :users="availableUsers"
                :is-loading="searching"
                :error="searchError"
                @select="addMember"
                @keydown.enter.prevent
            />
            <ul
                v-if="members.length"
                aria-label="Участники группы"
                class="flex min-w-0 flex-wrap gap-2 lg:col-span-full lg:row-start-2"
            >
                <li v-for="(member, index) in members" :key="member.userUuid" class="max-w-full">
                    <button
                        type="button"
                        class="flex min-h-10 max-w-full items-center gap-2 rounded-control bg-subtle px-3 text-sm hover:bg-action focus-visible:outline-accent"
                        :aria-label="`Убрать ${member.username} из группы`"
                        @click="removeMember(index)"
                    >
                        <span class="truncate">{{ member.username }}</span>
                        <span aria-hidden="true" class="text-lg">×</span>
                    </button>
                </li>
            </ul>
            <PrimaryButton
                type="submit"
                :disabled="!canCreate"
                class="disabled:cursor-not-allowed disabled:opacity-60 lg:col-start-3 lg:row-start-1"
            >
                {{ creating ? 'Создаём…' : 'Создать' }}
            </PrimaryButton>
        </fieldset>
        <p v-if="groupError" id="group-error" role="alert" class="mt-3 text-sm text-error">
            {{ groupError }}
        </p>
    </form>
</template>
