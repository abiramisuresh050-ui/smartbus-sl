import React, { createContext, useContext, useState, useEffect } from 'react';
import { authService } from '../services/authService';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [admin, setAdmin] = useState(authService.getStoredUser());
  const [token, setToken] = useState(authService.getToken());
  const [loading, setLoading] = useState(true);

  // Validate session on first load
  useEffect(() => {
    async function checkSession() {
      const storedToken = authService.getToken();
      if (storedToken) {
        try {
          const profile = await authService.getProfile();
          setAdmin(profile);
        } catch (error) {
          console.warn('Session verification failed:', error);
          authService.logout();
          setAdmin(null);
          setToken(null);
        }
      }
      setLoading(false);
    }
    checkSession();
  }, []);

  const login = async (usernameOrEmail, password) => {
    const data = await authService.login(usernameOrEmail, password);
    setToken(data.token);
    setAdmin(data.admin);
    return data;
  };

  const logout = () => {
    authService.logout();
    setAdmin(null);
    setToken(null);
  };

  const updateAdmin = (updatedAdmin) => {
    setAdmin((prev) => {
      const merged = { ...prev, ...updatedAdmin };
      localStorage.setItem('smartbus_admin_user', JSON.stringify(merged));
      return merged;
    });
  };

  const value = {
    admin,
    token,
    isAuthenticated: !!token,
    loading,
    login,
    logout,
    updateAdmin,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}

