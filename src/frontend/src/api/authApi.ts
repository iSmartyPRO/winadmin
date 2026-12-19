import type { MeResponse, TokenResponse } from './types'

export type LoginError = Error & { code?: string }

export const authApi = {
  login: async (login: string, password: string, totpCode?: string): Promise<TokenResponse> => {
    const res = await fetch('/api/v1/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ login, password, totpCode: totpCode || undefined }),
      credentials: 'include',
    })
    if (!res.ok) {
      const body = await res.json().catch(() => ({}))
      const err = new Error(body.message ?? 'Sign-in failed') as LoginError
      err.code = body.code
      throw err
    }
    return res.json()
  },

  refresh: async (): Promise<TokenResponse | null> => {
    const res = await fetch('/api/v1/auth/refresh', {
      method: 'POST',
      credentials: 'include',
    })
    if (!res.ok) return null
    return res.json()
  },

  logout: async (): Promise<void> => {
    await fetch('/api/v1/auth/logout', {
      method: 'POST',
      credentials: 'include',
    })
  },

  me: async (token: string): Promise<MeResponse> => {
    const res = await fetch('/api/v1/auth/me', {
      headers: { Authorization: `Bearer ${token}` },
    })
    if (!res.ok) throw new Error('Unauthorized')
    return res.json()
  },
}
