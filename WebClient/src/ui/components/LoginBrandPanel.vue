<script setup lang="ts">
import minxLogo from '../assets/minx-logo.png'
</script>

<template>
    <aside
        class="login-panel relative isolate overflow-hidden bg-panel px-6 py-6 text-on-panel lg:flex lg:min-h-[calc(100dvh-2rem)] lg:flex-col lg:justify-between lg:rounded-panel lg:p-10 xl:p-14"
    >
        <div class="relative flex items-center gap-3">
            <img :src="minxLogo" alt="" width="44" height="44" class="size-11" />
            <span class="text-2xl font-bold tracking-tight">MinX</span>
        </div>

        <div aria-hidden="true" class="relative mx-auto hidden aspect-square w-full max-w-80 lg:block">
            <div class="absolute inset-2 rounded-full border border-brand-cyan/25"></div>
            <div class="absolute inset-10 rounded-full border border-brand-sky/40"></div>
            <div
                class="absolute top-[26%] left-[12%] flex h-[36%] w-[68%] -rotate-10 flex-col justify-center gap-3 rounded-panel rounded-bl-sm border border-brand-cyan/50 bg-linear-to-br from-brand-cyan via-brand-sky to-brand-blue px-7 shadow-xl"
            >
                <div class="h-2 w-3/4 rounded-full bg-brand-mint"></div>
                <div class="h-2 w-1/2 rounded-full bg-brand-mint/70"></div>
            </div>
            <div
                class="absolute right-[9%] bottom-[20%] flex h-[28%] w-[53%] rotate-8 items-center justify-center gap-2 rounded-panel rounded-br-sm bg-linear-to-br from-brand-cyan via-brand-sky to-brand-blue shadow-xl"
            >
                <div class="size-2 rounded-full bg-brand-mint"></div>
                <div class="size-2 rounded-full bg-brand-mint"></div>
                <div class="size-2 rounded-full bg-brand-mint"></div>
            </div>
        </div>

        <p class="relative mt-3 text-sm lg:mt-0 lg:max-w-52 lg:text-base">Корпоративный мессенджер</p>
    </aside>
</template>

<style scoped>
.login-panel {
    background-image:
        radial-gradient(
            circle,
            color-mix(in srgb, var(--color-panel-accent) 24%, transparent) 1px,
            transparent 1px
        ),
        radial-gradient(ellipse at 60% 48%, var(--color-panel-light), transparent 70%);
    background-size:
        24px 24px,
        auto;
}
</style>
