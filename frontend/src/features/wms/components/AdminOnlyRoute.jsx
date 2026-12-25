import { Navigate, Outlet } from 'react-router-dom'

function hasAdminRole() {
  try {
    const roles = JSON.parse(sessionStorage.getItem('userRoles') || '[]')
    return Array.isArray(roles) && roles.includes('Admin')
  } catch {
    return false
  }
}

export default function AdminOnlyRoute() {
  if (!sessionStorage.getItem('accessToken')) {
    return <Navigate to="/login" replace />
  }

  if (!hasAdminRole()) {
    return <Navigate to="/dashboard" replace />
  }

  return <Outlet />
}
