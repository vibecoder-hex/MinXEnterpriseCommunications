import type { ChatMessage } from '@/domain/models/chat'
import type { ChatMemberDto } from '@/domain/models/chat-dto'

export type Chat = ReturnType<typeof createChatState> &
    (
        | { type: 'private'; recipientUsername: string; members: undefined }
        | { type: 'group'; recipientUsername: ''; members: ChatMemberDto[] }
    )

export function createChatState(id: string, title: string, creationTime: string) {
    return {
        id,
        title,
        initials: title.charAt(0).toUpperCase(),
        createdAt: new Date(creationTime),
        lastMessage: undefined as ChatMessage | undefined,
        messages: [] as ChatMessage[],
        unreadCount: 0,
        draft: '',
        error: '',
        isSubmitting: false,
        isDeleting: false,
        deleteError: '',
        historyError: '',
        retryOlder: false,
        isLoading: false,
        hasMore: false,
        refreshPending: false,
        historyAnchor: undefined as string | undefined,
    }
}
