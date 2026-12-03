import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export default function ProtectedRoute({ roles }) {
  const { user, loading } = useAuth();
  if (loading) return <div className="p-8 text-center">Loading...</div>;
  if (!user) return <Navigate to="/login" replace />;
  if (user.mustChangePassword && !window.location.pathname.startsWith('/change-password')) return <Navigate to="/change-password" replace />;
  if (roles && !roles.some(r => user.roles?.includes(r))) return <Navigate to="/unauthorized" replace />;
  return <Outlet />;
}
