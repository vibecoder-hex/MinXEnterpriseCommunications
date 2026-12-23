import { createRouter, createWebHistory } from 'vue-router'

import { getToken } from '@/infrastructure/session'
import ChatsView from '@/ui/views/ChatsView.vue'
import ClientView from '@/ui/views/ClientView.vue'
import ContactsView from '@/ui/views/ContactsView.vue'
import EmptySectionView from '@/ui/views/EmptySectionView.vue'
import GroupsView from '@/ui/views/GroupsView.vue'
import LoginView from '@/ui/views/LoginView.vue'
import ProfileView from '@/ui/views/ProfileView.vue'
import RegisterView from '@/ui/views/RegisterView.vue'

const router = createRouter({
    history: createWebHistory(import.meta.env.BASE_URL),
    routes: [
        { path: '/login', name: 'Вход', component: LoginView },
        { path: '/register', name: 'Регистрация', component: RegisterView },
        {
            path: '/',
            component: ClientView,
            // Дочерние маршруты наследуют признак requiresAuth от этого маршрута.
            meta: { requiresAuth: true },
            children: [
                { path: '', redirect: '/chats' },
                { path: 'chats', name: 'Чаты', component: ChatsView },
                { path: 'groups', name: 'Группы', component: GroupsView },
                {
                    path: 'calls',
                    name: 'Звонки',
                    component: EmptySectionView,
                    props: {
                        icon: 'calls',
                        heading: 'Звонки в разработке',
                        description: 'Здесь появится история ваших звонков.',
                    },
                },
                { path: 'contacts', name: 'Контакты', component: ContactsView },
                { path: 'profile', name: 'Профиль', component: ProfileView },
            ],
        },
    ],
})

router.beforeEach((to) => {
    if (to.meta.requiresAuth && !getToken()) return '/login'
    if ((to.path === '/login' || to.path === '/register') && getToken()) return '/chats'
})

router.afterEach((to) => {
    document.title = to.name ? `${String(to.name)} · MinX` : 'MinX'
})

export default router
