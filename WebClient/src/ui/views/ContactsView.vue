<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import type { ContactDto } from '@/domain/models/contact-dto'
import type { UserSearchItemDto } from '@/domain/models/user-search-item-dto'
import { HttpError, HttpStatusCode } from '@/infrastructure/http/http-status'
import { openPrivateChat } from '@/infrastructure/http/requests/chat-requests'
import {
  addContact,
  deleteContact,
  getContacts,
} from '@/infrastructure/http/requests/contact-requests'
import { endSession, getToken } from '@/infrastructure/session'
import PrimaryButton from '@/ui/components/buttons/PrimaryButton.vue'
import UserSearchField from '@/ui/components/fields/UserSearchField.vue'
import ContactList from '@/ui/components/lists/ContactList.vue'
import { useChatSession } from './chat-session'
import { useUserSearch } from './user-search'

const router = useRouter()
const { query, users, isLoading, error } = useUserSearch()
const { loadChats } = useChatSession()
const contacts = ref<ContactDto[]>([])
const selectedUser = ref<UserSearchItemDto>()
const isContact = computed(() =>
  contacts.value.some((contact) => contact.userUuid === selectedUser.value?.userUuid),
)
const loadingContacts = ref(true)
const listError = ref('')
const adding = ref(false)
const addError = ref('')
const deleting = ref(false)
const deleteError = ref('')
const notice = ref('')
const opening = ref(false)
const chatError = ref('')
const request = new AbortController()

onMounted(loadContacts)
onUnmounted(() => request.abort())

watch(query, () => {
  selectedUser.value = undefined
  chatError.value = ''
  addError.value = ''
  notice.value = ''
})

function sessionExpired(error: unknown) {
  if (!(error instanceof HttpError) || error.status !== HttpStatusCode.Unauthorized) return false
  endSession()
  void router.replace({ path: '/login', query: { expired: '1' } })
  return true
}

async function loadContacts() {
  loadingContacts.value = true
  listError.value = ''
  try {
    contacts.value = await getContacts(getToken(), request.signal)
  } catch (error) {
    if (request.signal.aborted || sessionExpired(error)) return
    listError.value = 'Не удалось загрузить контакты.'
  } finally {
    loadingContacts.value = false
  }
}

function selectUser(user: UserSearchItemDto) {
  selectedUser.value = user
  addError.value = ''
  notice.value = ''
  chatError.value = ''
}

async function saveContact() {
  const user = selectedUser.value
  if (!user || adding.value || isContact.value) return

  adding.value = true
  addError.value = ''
  try {
    await addContact(user.userUuid, getToken(), request.signal)
    notice.value = `${user.username} добавлен в контакты.`
  } catch (error) {
    if (request.signal.aborted || sessionExpired(error)) return
    const status = error instanceof HttpError ? error.status : undefined
    if (status !== HttpStatusCode.Conflict) {
      if (status === HttpStatusCode.BadRequest) addError.value = 'Нельзя добавить себя в контакты.'
      else if (status === HttpStatusCode.NotFound) addError.value = 'Пользователь не найден.'
      else addError.value = 'Не удалось добавить контакт. Попробуйте ещё раз.'
      return
    }
    notice.value = 'Пользователь уже в контактах.'
  } finally {
    adding.value = false
  }

  selectedUser.value = undefined
  await loadContacts()
}

async function openChat(username: string) {
  if (opening.value) return
  opening.value = true
  chatError.value = ''
  try {
    const chat = await openPrivateChat(username, getToken(), request.signal)
    if (request.signal.aborted) return
    void loadChats()
    await router.push({ path: '/chats', query: { chat: chat.chatUuid } })
  } catch (error) {
    if (request.signal.aborted || sessionExpired(error)) return
    chatError.value =
      error instanceof HttpError && error.status === HttpStatusCode.BadRequest
        ? 'Нельзя открыть чат с самим собой.'
        : 'Не удалось открыть чат. Попробуйте ещё раз.'
  } finally {
    opening.value = false
  }
}

async function removeContact(contactUuid: string, username: string) {
  if (deleting.value || adding.value || opening.value || loadingContacts.value) return
  if (!window.confirm(`Удалить «${username}» из контактов?`)) return

  deleting.value = true
  deleteError.value = ''
  notice.value = ''
  try {
    await deleteContact(contactUuid, getToken(), request.signal)
  } catch (error) {
    if (request.signal.aborted || sessionExpired(error)) return
    if (!(error instanceof HttpError) || error.status !== HttpStatusCode.NotFound) {
      deleteError.value = 'Не удалось удалить контакт. Попробуйте ещё раз.'
      return
    }
  } finally {
    deleting.value = false
  }

  if (!request.signal.aborted) {
    contacts.value = contacts.value.filter((contact) => contact.contactUuid !== contactUuid)
  }
}
</script>

<template>
  <div class="max-w-2xl space-y-5">
    <fieldset
      :disabled="adding || opening || deleting"
      class="min-w-0 rounded-panel border border-line/30 bg-surface p-4 sm:p-6"
    >
      <UserSearchField
        v-model="query"
        :users="users"
        :is-loading="isLoading"
        :error="error"
        @select="selectUser"
      />
      <div v-if="selectedUser" class="mt-4 flex flex-wrap items-center gap-3">
        <span class="min-w-0 flex-auto font-semibold wrap-anywhere">{{
          selectedUser.username
        }}</span>
        <span v-if="isContact" class="text-sm text-muted">В контактах</span>
        <PrimaryButton
          v-else
          type="button"
          class="sm:w-auto disabled:opacity-60"
          :disabled="loadingContacts"
          @click="saveContact"
        >
          {{ adding ? 'Добавляем…' : 'Добавить' }}
        </PrimaryButton>
        <button
          type="button"
          class="min-h-11 cursor-pointer px-2 text-sm font-semibold underline focus-visible:outline-accent"
          @click="openChat(selectedUser.username)"
        >
          Написать
        </button>
      </div>
      <p v-if="notice" role="status" class="mt-3 text-sm text-muted">{{ notice }}</p>
      <p v-if="addError" role="alert" class="mt-3 text-sm text-error">{{ addError }}</p>
    </fieldset>
    <p v-if="opening" role="status" class="text-sm text-muted">Открываем чат…</p>
    <p v-if="chatError" role="alert" class="text-sm text-error">{{ chatError }}</p>
    <p v-if="deleteError" role="alert" class="text-sm text-error">{{ deleteError }}</p>
    <div v-if="listError" role="alert" class="text-error">
      {{ listError }}
      <button
        type="button"
        class="p-2 text-ink underline focus-visible:outline-accent"
        @click="loadContacts"
      >
        Повторить
      </button>
    </div>
    <p v-else-if="loadingContacts" role="status" class="text-muted">Загружаем контакты…</p>
    <p v-else-if="!contacts.length" class="text-muted">Контактов пока нет.</p>
    <ContactList
      v-if="contacts.length"
      :contacts="contacts"
      :disabled="opening || adding || deleting || loadingContacts"
      @open-chat="openChat"
      @delete-contact="removeContact"
    />
  </div>
</template>
