import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

import { getToken } from '../session'

const chatHubUrl = `${(import.meta.env.VITE_API_BASE_URL || '/api').replace(/\/+$/, '')}/Chat`

export const signalrClient = new HubConnectionBuilder()
  .withUrl(chatHubUrl, { accessTokenFactory: () => getToken() ?? '' })
  .configureLogging(LogLevel.Warning)
  .withAutomaticReconnect()
  .build()
