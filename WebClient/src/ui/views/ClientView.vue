<script setup lang="ts">
import { useTemplateRef, watch } from 'vue'
import { RouterLink, RouterView, useRoute } from 'vue-router'

import minxLogo from '@/ui/assets/minx-logo.png'
import ClientIcon from '@/ui/components/ClientIcon.vue'

const route = useRoute()
const heading = useTemplateRef<HTMLHeadingElement>('heading')

const sections = [
  { path: '/chats', label: 'Чаты', icon: 'chats' },
  { path: '/calls', label: 'Звонки', icon: 'calls' },
  { path: '/contacts', label: 'Контакты', icon: 'contacts' },
  { path: '/profile', label: 'Профиль', icon: 'profile' },
] as const

// Переносим фокус после обновления заголовка раздела в DOM.
watch(
  () => route.path,
  () => heading.value?.focus(),
  { flush: 'post' },
)
</script>

<template>
  <div
    class="min-h-dvh md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-4 md:p-4 lg:grid-cols-[17rem_minmax(0,1fr)]"
  >
    <aside
      class="flex items-center justify-between bg-panel px-5 py-3 text-on-accent md:sticky md:top-4 md:h-[calc(100dvh-2rem)] md:flex-col md:items-stretch md:justify-start md:rounded-panel md:p-5"
    >
      <div
        class="flex items-center gap-3 md:border-b md:border-panel-accent/20 md:px-2 md:pt-3 md:pb-7"
      >
        <img :src="minxLogo" alt="" width="40" height="40" class="size-9 md:size-10" />
        <span class="text-2xl font-bold tracking-tight">MinX</span>
      </div>

      <nav
        aria-label="Основное меню"
        class="fixed inset-x-0 bottom-0 z-10 grid grid-cols-4 gap-1 border-t border-line/30 bg-surface px-2 pt-2 pb-[max(0.5rem,env(safe-area-inset-bottom))] text-muted md:static md:mt-6 md:flex md:flex-1 md:flex-col md:gap-2 md:border-0 md:bg-transparent md:p-0 md:text-panel-accent"
      >
        <RouterLink
          v-for="section in sections"
          :key="section.path"
          :to="section.path"
          exact-active-class="bg-subtle text-accent md:bg-panel-accent md:text-panel"
          class="flex min-h-12 flex-col items-center justify-center gap-1 rounded-control px-1 py-2 text-xs font-semibold transition-colors hover:bg-accent/10 focus-visible:outline-2 focus-visible:outline-accent md:flex-row md:justify-start md:gap-3 md:px-4 md:text-sm md:hover:bg-panel-light md:hover:text-on-accent md:focus-visible:outline-panel-accent"
          :class="{ 'md:mt-auto': section.icon === 'profile' }"
        >
          <ClientIcon :name="section.icon" class="size-5 shrink-0" />
          {{ section.label }}
        </RouterLink>
      </nav>
    </aside>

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
