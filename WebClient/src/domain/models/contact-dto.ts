import type { UserStatus } from '../enums/user'
import type { UserProfileDto } from './user-profile-dto'

export interface ContactDto {
    contactUuid: string
    userUuid: string
    user: UserProfileDto & { status: UserStatus }
}
