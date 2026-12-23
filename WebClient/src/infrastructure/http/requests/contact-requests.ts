import type { ContactDto } from '@/domain/models/contact-dto'

import { apiClient } from '../api-client'

export async function getContacts(token: string | null, signal: AbortSignal) {
    const { data } = await apiClient.get<ContactDto[]>('/Contacts', {
        headers: { Authorization: `Bearer ${token}` },
        signal,
    })
    return data
}

export async function addContact(userUuid: string, token: string | null, signal: AbortSignal) {
    const { data } = await apiClient.post<{ contactUuid: string }>(
        '/Contacts',
        { userUuid },
        {
            headers: { Authorization: `Bearer ${token}` },
            signal,
        },
    )
    return data
}

export async function deleteContact(
    contactUuid: string,
    token: string | null,
    signal: AbortSignal,
) {
    await apiClient.delete(`/Contacts/${contactUuid}`, {
        headers: { Authorization: `Bearer ${token}` },
        signal,
    })
}
