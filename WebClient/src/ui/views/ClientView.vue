<script setup lang="ts">
import { computed, ref, useTemplateRef, watch } from 'vue'
import { RouterLink, RouterView, useRoute } from 'vue-router'

import minxLogo from '@/ui/assets/minx-logo.png'
import ClientIcon from '@/ui/components/ClientIcon.vue'
import { provideChatSession } from '@/ui/composables/chat/chat-session'

const route = useRoute()
const { chats } = provideChatSession()
const unreadCount = computed(() => chats.value.reduce((sum, chat) => sum + chat.unreadCount, 0))
const main = useTemplateRef<HTMLElement>('main')
const heading = useTemplateRef<HTMLHeadingElement>('heading')
const isMenuCollapsed = ref(false)

const sections = [
    { path: '/chats', label: 'Чаты', icon: 'chats' },
    { path: '/groups', label: 'Группы', icon: 'groups' },
    { path: '/calls', label: 'Звонки', icon: 'calls' },
    { path: '/contacts', label: 'Контакты', icon: 'contacts' },
    { path: '/profile', label: 'Профиль', icon: 'profile' },
] as const

// Переносим фокус на заголовок после смены содержимого раздела.
watch(
    () => route.fullPath,
    () => {
        const activeHeading =
            main.value?.querySelector<HTMLElement>('[data-chat-detail] h1') ?? heading.value
        activeHeading?.focus()
    },
    { flush: 'post' },
)
</script>

<template>
    <div
        class="group/client min-h-dvh md:grid md:grid-cols-[var(--menu-width)_minmax(0,1fr)] md:gap-4 md:p-4 md:has-[>main>[data-chat-detail]]:pr-0 md:has-[>main>[data-chat-detail]]:pb-0 motion-safe:md:transition-[grid-template-columns]"
        :class="
            isMenuCollapsed ? 'md:[--menu-width:5rem]' : 'md:[--menu-width:15rem] lg:[--menu-width:17rem]'
        "
    >
        <aside
            class="flex items-center justify-between bg-panel px-5 py-3 text-on-panel md:sticky md:top-4 md:h-[calc(100dvh-2rem)] md:flex-col md:items-stretch md:justify-start md:rounded-panel"
            :class="isMenuCollapsed ? 'md:p-3' : 'md:p-5'"
        >
            <div
                class="flex items-center gap-3 md:overflow-hidden md:border-b md:border-panel-accent/20"
                :class="isMenuCollapsed ? 'md:flex-col md:py-3' : 'md:px-2 md:pt-3 md:pb-7'"
            >
                <img :src="minxLogo" alt="" width="40" height="40" class="size-9 shrink-0 md:size-10" />
                <span class="text-2xl font-bold tracking-tight" :class="{ 'md:sr-only': isMenuCollapsed }">
                    MinX
                </span>
                <button
                    type="button"
                    class="hidden size-11 shrink-0 cursor-pointer place-items-center rounded-control text-panel-accent transition-colors hover:bg-panel-light hover:text-on-panel focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-panel-accent md:grid"
                    :class="{ 'md:ml-auto': !isMenuCollapsed }"
                    :aria-label="isMenuCollapsed ? 'Развернуть меню' : 'Свернуть меню'"
                    :title="isMenuCollapsed ? 'Развернуть меню' : 'Свернуть меню'"
                    :aria-expanded="!isMenuCollapsed"
                    aria-controls="client-menu"
                    @click="isMenuCollapsed = !isMenuCollapsed"
                >
                    <ClientIcon
                        name="chevron-left"
                        class="size-5"
                        :class="{ 'rotate-180': isMenuCollapsed }"
                    />
                </button>
            </div>

            <nav
                id="client-menu"
                aria-label="Основное меню"
                class="fixed inset-x-0 bottom-0 z-10 grid grid-cols-5 gap-0 sm:gap-1 border-t border-panel-accent/20 bg-panel px-2 pt-2 pb-[max(0.5rem,env(safe-area-inset-bottom))] text-on-panel max-md:group-has-[[data-chat-detail]]/client:hidden md:static md:mt-6 md:flex md:flex-1 md:flex-col md:gap-2 md:border-0 md:bg-transparent md:p-0"
            >
                <RouterLink
                    v-for="section in sections"
                    :key="section.path"
                    :to="section.path"
                    exact-active-class="bg-panel-accent text-black"
                    class="flex min-h-12 flex-col items-center justify-center gap-1 rounded-control px-0 py-2 text-[11px] sm:px-1 sm:text-xs font-semibold transition-colors hover:bg-panel-light hover:text-on-panel focus-visible:outline-2 focus-visible:outline-panel-accent md:flex-row md:text-sm"
                    :class="{
                        'md:justify-start md:gap-3 md:px-4': !isMenuCollapsed,
                        'md:mt-auto': section.icon === 'profile',
                    }"
                    :title="isMenuCollapsed ? section.label : undefined"
                >
                    <span class="relative">
                        <ClientIcon :name="section.icon" class="size-5 shrink-0" />
                        <span
                            v-if="section.path === '/chats' && unreadCount"
                            class="absolute -top-2 -right-3 min-w-4 rounded-full bg-action px-1 text-center text-xs text-ink"
                        >
                            <span class="sr-only">Непрочитанных сообщений: </span>{{ unreadCount }}
                        </span>
                    </span>
                    <span :class="{ 'md:sr-only': isMenuCollapsed }">{{ section.label }}</span>
                </RouterLink>
            </nav>
        </aside>

        <main
            ref="main"
            class="mx-auto w-full max-w-6xl px-4 pt-7 pb-[calc(6rem+env(safe-area-inset-bottom))] has-[>[data-chat-detail]]:max-w-none has-[>[data-chat-detail]]:px-0 has-[>[data-chat-detail]]:pb-0 sm:px-7 md:py-9 lg:px-12"
        >
            <h1
                ref="heading"
                tabindex="-1"
                class="mb-6 text-3xl font-bold tracking-tight has-[+[data-chat-detail]]:hidden focus:outline-none sm:text-4xl md:mb-8"
            >
                {{ route.name }}
            </h1>
            <RouterView />
        </main>
    </div>
</template>
