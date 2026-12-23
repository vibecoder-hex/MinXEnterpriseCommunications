import { computed, ref, watch } from 'vue'

const themeKey = 'minx.theme'
const systemTheme = window.matchMedia('(prefers-color-scheme: dark)')
const isSystemDark = ref(systemTheme.matches)
const themePreference = ref(getStoredTheme())

export const isDarkTheme = computed(() =>
    themePreference.value === null ? isSystemDark.value : themePreference.value === 'dark',
)

watch(
    themePreference,
    (theme) => {
        if (theme) document.documentElement.dataset.theme = theme
    },
    { immediate: true, flush: 'sync' },
)

systemTheme.addEventListener('change', ({ matches }) => {
    isSystemDark.value = matches
})

function getStoredTheme() {
    try {
        const theme = localStorage.getItem(themeKey)
        if (theme === 'light' || theme === 'dark') return theme
    } catch {
        // Если хранилище недоступно, используем тему системы.
    }

    return null
}

export function toggleTheme() {
    const theme = isDarkTheme.value ? 'light' : 'dark'
    themePreference.value = theme

    try {
        localStorage.setItem(themeKey, theme)
    } catch {
        // Выбор действует до перезагрузки страницы.
    }
}
