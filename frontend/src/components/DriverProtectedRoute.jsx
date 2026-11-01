import React from 'react';
import { Navigate, useLocation, Outlet } from 'react-router-dom';
import { useDriverAuth } from '../contexts/DriverAuthContext';

export default function DriverProtectedRoute() {
  const { isAuthenticated, loading } = useDriverAuth();
  const location = useLocation();

  if (loading) {
    return (
      <div className="min-h-screen bg-slate-950 flex flex-col items-center justify-center p-4">
        <div className="w-12 h-12 border-4 border-amber-500 border-t-transparent rounded-full animate-spin"></div>
        <p className="mt-4 text-slate-400 font-medium text-sm">Verifying Driver Shift Session...</p>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/driver/login" state={{ from: location }} replace />;
  }

  return <Outlet />;
}

