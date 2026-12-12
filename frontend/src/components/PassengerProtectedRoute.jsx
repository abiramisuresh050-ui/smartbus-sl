import React from 'react';
import { Navigate, useLocation, Outlet } from 'react-router-dom';
import { usePassengerAuth } from '../contexts/PassengerAuthContext';

export default function PassengerProtectedRoute() {
  const { isAuthenticated, loading } = usePassengerAuth();
  const location = useLocation();

  if (loading) {
    return (
      <div className="min-h-screen bg-slate-950 flex flex-col items-center justify-center p-4">
        <div className="w-12 h-12 border-4 border-emerald-500 border-t-transparent rounded-full animate-spin"></div>
        <p className="mt-4 text-slate-400 font-medium text-sm">Verifying Commuter Session...</p>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/passenger/login" state={{ from: location }} replace />;
  }

  return <Outlet />;
}

