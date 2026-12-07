import type { Chat } from '@/domain/models/chat'

export const demoChats: Chat[] = [
  {
    id: '1',
    title: 'Анна Волкова',
    initials: 'АВ',
    recipientUsername: 'anna.volkova',
    unreadCount: 2,
    messages: [
      {
        senderName: 'Анна Волкова',
        text: 'Привет! Я собрала правки по навигации и мобильной версии.',
        sentAt: new Date('2026-12-03T10:54:00'),
      },
      {
        text: 'Привет! Пришли, пожалуйста, макет, когда обновишь его.',
        sentAt: new Date('2026-12-03T11:02:00'),
      },
      {
        senderName: 'Анна Волкова',
        text: 'Готово. Поправила отступы и выделила непрочитанные сообщения.',
        sentAt: new Date('2026-12-03T11:35:00'),
      },
      {
        senderName: 'Анна Волкова',
        text: 'Посмотри, пожалуйста, обновлённый макет списка чатов.',
        sentAt: new Date('2026-12-03T11:42:00'),
      },
    ],
  },
  {
    id: '2',
    title: 'Команда MinX',
    initials: 'М',
    unreadCount: 5,
    messages: [
      {
        senderName: 'Ирина',
        text: 'Коллеги, когда сегодня сможем обсудить текущую сборку?',
        sentAt: new Date('2026-12-03T09:20:00'),
      },
      {
        text: 'Давайте после обеда. Покажу, как выглядят чаты на телефоне.',
        sentAt: new Date('2026-12-03T09:24:00'),
      },
      {
        senderName: 'Алексей',
        text: 'Я свободен с двух.',
        sentAt: new Date('2026-12-03T09:36:00'),
      },
      {
        senderName: 'Ольга',
        text: 'Мне тоже подходит. Подготовлю замечания по тёмной теме.',
        sentAt: new Date('2026-12-03T09:55:00'),
      },
      {
        senderName: 'Алексей',
        text: 'Тестовая сборка уже на стенде.',
        sentAt: new Date('2026-12-03T10:03:00'),
      },
      {
        senderName: 'Ольга',
        text: 'Проверю её до встречи.',
        sentAt: new Date('2026-12-03T10:12:00'),
      },
      {
        senderName: 'Ирина',
        text: 'Встреча по проекту начнётся в 14:00.',
        sentAt: new Date('2026-12-03T10:18:00'),
      },
    ],
  },
  {
    id: '3',
    title: 'Максим Орлов',
    initials: 'МО',
    recipientUsername: 'maxim.orlov',
    unreadCount: 0,
    messages: [
      {
        senderName: 'Максим Орлов',
        text: 'Когда сможешь прислать материалы к встрече?',
        sentAt: new Date('2026-12-03T08:58:00'),
      },
      {
        text: 'Отправлю материалы после обеда.',
        sentAt: new Date('2026-12-03T09:05:00'),
      },
    ],
  },
  {
    id: '4',
    title: 'Поддержка',
    initials: 'П',
    unreadCount: 1,
    messages: [
      {
        text: 'Не получается открыть тестовый стенд. Проверьте, пожалуйста, доступ.',
        sentAt: new Date('2026-12-02T15:40:00'),
      },
      {
        senderName: 'Ксения',
        text: 'Вижу проблему. Передала команде.',
        sentAt: new Date('2026-12-02T15:48:00'),
      },
      {
        senderName: 'Олег',
        text: 'Доступ к тестовому стенду восстановлен.',
        sentAt: new Date('2026-12-02T16:30:00'),
      },
    ],
  },
  {
    id: '5',
    title: 'Елена Соколова',
    initials: 'ЕС',
    recipientUsername: 'elena.sokolova',
    unreadCount: 0,
    messages: [
      {
        text: 'Отправил обновлённый план встречи на почту.',
        sentAt: new Date('2026-12-02T12:06:00'),
      },
      {
        senderName: 'Елена Соколова',
        text: 'Спасибо, получила!',
        sentAt: new Date('2026-12-02T12:15:00'),
      },
    ],
  },
  {
    id: '6',
    title: 'Дмитрий Ким',
    initials: 'ДК',
    recipientUsername: 'dmitry.kim',
    unreadCount: 0,
    messages: [
      {
        text: 'Оставляем созвон на завтра?',
        sentAt: new Date('2026-12-01T16:57:00'),
      },
      {
        senderName: 'Дмитрий Ким',
        text: 'Перенесём созвон на четверг?',
        sentAt: new Date('2026-12-01T17:10:00'),
      },
    ],
  },
]
