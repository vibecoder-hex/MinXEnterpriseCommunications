<script setup lang="ts">
defineProps<{
  name: 'chats' | 'calls' | 'contacts' | 'profile' | 'chevron-left' | 'logout' | 'moon' | 'sun'
}>()
</script>

<template>
  <svg
    viewBox="0 0 24 24"
    fill="none"
    stroke="currentColor"
    stroke-width="1.7"
    stroke-linecap="round"
    stroke-linejoin="round"
    aria-hidden="true"
  >
    <template v-if="name === 'chats'">
      <path
        d="M17 11.5a3 3 0 0 1-3 3H8l-4.5 3v-4a3 3 0 0 1-1-2V6a3 3 0 0 1 3-3H14a3 3 0 0 1 3 3z"
      />
      <path d="M20 8.5a3 3 0 0 1 1.5 2.6v9.4l-4.5-3h-5" />
    </template>
    <path
      v-else-if="name === 'calls'"
      d="m7.5 3 2.1 4.7a1 1 0 0 1-.2 1.1l-1.6 1.7a15 15 0 0 0 5.7 5.7l1.7-1.6a1 1 0 0 1 1.1-.2l4.7 2.1v2a2.5 2.5 0 0 1-2.8 2.5C10.3 20.1 3.9 13.7 3 5.8A2.5 2.5 0 0 1 5.5 3z"
    />
    <template v-else-if="name === 'contacts'">
      <rect x="5" y="2.5" width="15" height="19" rx="3" />
      <path d="M3 7h3m-3 5h3m-3 5h3m3.3-.8a3.7 3.7 0 0 1 6.4 0" />
      <circle cx="12.5" cy="9" r="2.4" />
    </template>
    <template v-else-if="name === 'profile'">
      <circle cx="12" cy="7.5" r="3.7" />
      <path d="M4.5 20a7.5 7.5 0 0 1 15 0z" />
    </template>
    <path v-else-if="name === 'chevron-left'" d="m15 6-6 6 6 6" />
    <path
      v-else-if="name === 'moon'"
      d="M20.5 15.1A8.8 8.8 0 0 1 8.9 3.5a8.8 8.8 0 1 0 11.6 11.6z"
    />
    <template v-else-if="name === 'sun'">
      <circle cx="12" cy="12" r="4" />
      <path
        d="M12 2v2m0 16v2M2 12h2m16 0h2M4.9 4.9l1.4 1.4m11.4 11.4 1.4 1.4m0-14.2-1.4 1.4M6.3 17.7l-1.4 1.4"
      />
    </template>
    <template v-else>
      <path d="M10 4H5a1 1 0 0 0-1 1v14a1 1 0 0 0 1 1h5m5-13 5 5-5 5m-6-5h11" />
    </template>
  </svg>
</template>
