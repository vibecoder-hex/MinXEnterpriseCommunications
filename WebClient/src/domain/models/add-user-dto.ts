export interface AddUserDto {
    username: string
    password: string
    phoneNumber: string
    email?: string | null
}
