import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { api, setAccessToken } from './api'
import type { AuthResponse, LoginRequest, RegisterRequest } from '../types/api'
import type { Role, UserDto } from '../types/api'

const USER_KEY = 'ec_user'

interface AuthContextValue {
  user: UserDto | null
  login: (request: LoginRequest) => Promise<void>
  register: (request: RegisterRequest) => Promise<void>
  logout: () => void
  hasRole: (...roles: Role[]) => boolean
}

const AuthContext = createContext<AuthContextValue | null>(null)

function readStoredUser(): UserDto | null {
  const raw = localStorage.getItem(USER_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as UserDto
  } catch {
    return null
  }
}

function applyAuthResponse(response: AuthResponse) {
  setAccessToken(response.accessToken)
  localStorage.setItem(USER_KEY, JSON.stringify(response.user))
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserDto | null>(readStoredUser)

  const login = useCallback(async (request: LoginRequest) => {
    const response = await api.post<AuthResponse>('/api/v1/auth/login', request)
    applyAuthResponse(response)
    setUser(response.user)
  }, [])

  const register = useCallback(async (request: RegisterRequest) => {
    const response = await api.post<AuthResponse>('/api/v1/auth/register', request)
    applyAuthResponse(response)
    setUser(response.user)
  }, [])

  const logout = useCallback(() => {
    setAccessToken(null)
    localStorage.removeItem(USER_KEY)
    setUser(null)
  }, [])

  const hasRole = useCallback((...roles: Role[]) => !!user && roles.some((role) => user.roles.includes(role)), [user])

  const value = useMemo(() => ({ user, login, register, logout, hasRole }), [user, login, register, logout, hasRole])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used within an AuthProvider')
  return context
}
