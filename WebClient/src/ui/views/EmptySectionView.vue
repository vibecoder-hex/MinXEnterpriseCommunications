<script setup lang="ts">
import ClientIcon from '@/ui/components/ClientIcon.vue'

defineProps<{
    icon: 'chats' | 'calls' | 'contacts'
    heading?: string
    description?: string
}>()
</script>

<template>
    <section
        class="grid min-h-72 place-content-center justify-items-center rounded-panel border border-line/30 bg-surface px-5 py-12 text-center md:min-h-96"
    >
        <div class="mb-6 grid size-20 place-items-center rounded-panel bg-subtle text-accent">
            <ClientIcon :name="icon" class="size-9" />
        </div>
        <h2 v-if="heading" class="text-xl font-semibold tracking-tight sm:text-2xl">{{ heading }}</h2>
        <p v-if="description" class="mt-2 max-w-80 text-sm leading-6 text-muted">{{ description }}</p>
    </section>
</template>
