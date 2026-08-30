import { Navigate } from 'react-router-dom'
import { useAuth } from '../lib/auth'
import type { Role } from '../types/api'

interface ProtectedRouteProps {
  children: React.ReactNode
  roles?: Role[]
}

export default function ProtectedRoute({ children, roles }: ProtectedRouteProps) {
  const { user, hasRole } = useAuth()

  if (!user) return <Navigate to="/login" replace />
  if (roles && !hasRole(...roles)) return <Navigate to="/" replace />

  return <>{children}</>
}
