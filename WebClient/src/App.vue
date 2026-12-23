<script setup lang="ts">
import { RouterView } from 'vue-router'

import ClientIcon from '@/ui/components/ClientIcon.vue'
import { isDarkTheme, toggleTheme } from '@/ui/theme'
</script>

<template>
    <div class="relative">
        <button
            type="button"
            class="absolute top-2 right-5 z-10 grid size-11 cursor-pointer place-items-center rounded-control border border-line bg-action text-ink transition-colors hover:bg-action-hover focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-accent md:top-13 md:right-7 lg:right-12"
            aria-label="Тёмная тема"
            :aria-pressed="isDarkTheme"
            :title="isDarkTheme ? 'Включить светлую тему' : 'Включить тёмную тему'"
            @click="toggleTheme"
        >
            <ClientIcon :name="isDarkTheme ? 'sun' : 'moon'" class="size-5" />
        </button>

        <RouterView />
    </div>
</template>
