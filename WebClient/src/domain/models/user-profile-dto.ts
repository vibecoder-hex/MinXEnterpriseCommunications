import type { UserRole } from '../enums/user'

export interface UserProfileDto {
    username: string
    email: string | null
    role: UserRole
    phoneNumber: string
    mediaUrl: string | null
}
