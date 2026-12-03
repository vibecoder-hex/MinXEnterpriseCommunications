<script setup lang="ts">
import { ref, useTemplateRef, watch } from 'vue'
import { RouterLink, RouterView, useRoute } from 'vue-router'

import minxLogo from '@/ui/assets/minx-logo.png'
import ClientIcon from '@/ui/components/ClientIcon.vue'
import { isDarkTheme, toggleTheme } from '@/ui/theme'

const route = useRoute()
const heading = useTemplateRef<HTMLHeadingElement>('heading')
const isMenuCollapsed = ref(false)

const sections = [
  { path: '/chats', label: 'Чаты', icon: 'chats' },
  { path: '/calls', label: 'Звонки', icon: 'calls' },
  { path: '/contacts', label: 'Контакты', icon: 'contacts' },
  { path: '/profile', label: 'Профиль', icon: 'profile' },
] as const

// Переносим фокус на заголовок после смены содержимого раздела.
watch(
  () => route.fullPath,
  () => heading.value?.focus(),
  { flush: 'post' },
)
</script>

<template>
  <div
    class="relative min-h-dvh md:grid md:grid-cols-[var(--menu-width)_minmax(0,1fr)] md:gap-4 md:p-4 motion-safe:md:transition-[grid-template-columns]"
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
        class="fixed inset-x-0 bottom-0 z-10 grid grid-cols-4 gap-1 border-t border-panel-accent/20 bg-panel px-2 pt-2 pb-[max(0.5rem,env(safe-area-inset-bottom))] text-on-panel md:static md:mt-6 md:flex md:flex-1 md:flex-col md:gap-2 md:border-0 md:bg-transparent md:p-0"
      >
        <RouterLink
          v-for="section in sections"
          :key="section.path"
          :to="section.path"
          exact-active-class="bg-panel-accent text-black"
          class="flex min-h-12 flex-col items-center justify-center gap-1 rounded-control px-1 py-2 text-xs font-semibold transition-colors hover:bg-panel-light hover:text-on-panel focus-visible:outline-2 focus-visible:outline-panel-accent md:flex-row md:text-sm"
          :class="{
            'md:justify-start md:gap-3 md:px-4': !isMenuCollapsed,
            'md:mt-auto': section.icon === 'profile',
          }"
          :title="isMenuCollapsed ? section.label : undefined"
        >
          <ClientIcon :name="section.icon" class="size-5 shrink-0" />
          <span :class="{ 'md:sr-only': isMenuCollapsed }">{{ section.label }}</span>
        </RouterLink>
      </nav>
    </aside>

    <button
      type="button"
      class="absolute top-2 right-5 grid size-11 cursor-pointer place-items-center rounded-control border border-line bg-action text-ink transition-colors hover:bg-action-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-panel-accent md:top-13 md:right-7 md:focus-visible:outline-accent lg:right-12"
      aria-label="Тёмная тема"
      :aria-pressed="isDarkTheme"
      :title="isDarkTheme ? 'Включить светлую тему' : 'Включить тёмную тему'"
      @click="toggleTheme"
    >
      <ClientIcon :name="isDarkTheme ? 'sun' : 'moon'" class="size-5" />
    </button>

    <main
      class="mx-auto w-full max-w-6xl px-4 pt-7 pb-[calc(6rem+env(safe-area-inset-bottom))] sm:px-7 md:py-9 lg:px-12"
    >
      <h1
        ref="heading"
        tabindex="-1"
        class="mb-6 text-3xl font-bold tracking-tight focus:outline-none sm:text-4xl md:mb-8"
      >
        {{ route.name }}
      </h1>
      <RouterView />
    </main>
  </div>
</template>
