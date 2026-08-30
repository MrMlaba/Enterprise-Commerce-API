import type { ProblemDetails } from '../types/api'

// Falls back to the port the backend's launchSettings.json assigns by default in Development —
// see the frontend README for how to point this at a different instance (e.g. the Dockerized API).
const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5271'
const ACCESS_TOKEN_KEY = 'ec_access_token'

export class ApiError extends Error {
  status: number
  errors?: Record<string, string[]>

  constructor(status: number, message: string, errors?: Record<string, string[]>) {
    super(message)
    this.status = status
    this.errors = errors
  }
}

export function getAccessToken(): string | null {
  return localStorage.getItem(ACCESS_TOKEN_KEY)
}

export function setAccessToken(token: string | null): void {
  if (token) localStorage.setItem(ACCESS_TOKEN_KEY, token)
  else localStorage.removeItem(ACCESS_TOKEN_KEY)
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers)
  headers.set('Content-Type', 'application/json')

  const token = getAccessToken()
  if (token) headers.set('Authorization', `Bearer ${token}`)

  const response = await fetch(`${API_BASE_URL}${path}`, { ...options, headers })

  if (response.status === 401 && token) {
    // The access token this app holds is missing/expired/rejected. This demo doesn't implement
    // silent refresh-token rotation (see frontend README) — the honest, simple response is to sign
    // the user out and send them back to log in again, rather than pretending to still be authenticated.
    setAccessToken(null)
    window.location.href = '/login'
  }

  if (response.status === 204) return undefined as T

  // Success responses are 'application/json'; every error response is 'application/problem+json'
  // (RFC 9457, written by DomainExceptionHandler/ValidationFilter on the backend) — matching only
  // 'application/json' silently missed every error body, falling back to the generic HTTP status
  // text instead of the backend's actual message. Matching plain 'json' catches both.
  const isJson = response.headers.get('content-type')?.includes('json')
  const body = isJson ? await response.json() : undefined

  if (!response.ok) {
    const problem = body as ProblemDetails | undefined
    throw new ApiError(response.status, problem?.detail ?? problem?.title ?? response.statusText, problem?.errors)
  }

  return body as T
}

export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body?: unknown, headers?: HeadersInit) =>
    request<T>(path, { method: 'POST', body: body !== undefined ? JSON.stringify(body) : undefined, headers }),
  put: <T>(path: string, body?: unknown) => request<T>(path, { method: 'PUT', body: JSON.stringify(body) }),
  delete: <T>(path: string) => request<T>(path, { method: 'DELETE' }),
}
