import axios from 'axios'

import { HttpError } from './http-status'

export const apiClient = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL || '/api',
})

apiClient.interceptors.response.use(undefined, (error: unknown) => {
    if (!axios.isAxiosError<unknown>(error)) throw error

    throw new HttpError(error.message, error.response?.status, error.response?.data)
})
