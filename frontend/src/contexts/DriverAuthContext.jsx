import React, { createContext, useContext, useState, useEffect } from 'react';
import driverAuthService from '../services/driverAuthService';

const DriverAuthContext = createContext(null);

export function DriverAuthProvider({ children }) {
  const [driver, setDriver] = useState(driverAuthService.getStoredUser());
  const [token, setToken] = useState(driverAuthService.getToken());
  const [loading, setLoading] = useState(true);

  // Validate driver session on mount
  useEffect(() => {
    async function checkDriverSession() {
      const storedToken = driverAuthService.getToken();
      if (storedToken) {
        try {
          const profile = await driverAuthService.getProfile();
          setDriver(profile);
          localStorage.setItem('smartbus_driver_user', JSON.stringify(profile));
        } catch (error) {
          console.warn('Driver session verification failed:', error);
          await driverAuthService.logout();
          setDriver(null);
          setToken(null);
        }
      }
      setLoading(false);
    }
    checkDriverSession();
  }, []);

  const login = async (identifier, password) => {
    const data = await driverAuthService.login(identifier, password);
    setToken(data.token);
    setDriver(data.driver);
    return data;
  };

  const logout = async () => {
    await driverAuthService.logout();
    setDriver(null);
    setToken(null);
  };

  const refreshProfile = async () => {
    try {
      const profile = await driverAuthService.getProfile();
      setDriver(profile);
      localStorage.setItem('smartbus_driver_user', JSON.stringify(profile));
      return profile;
    } catch (err) {
      console.error('Failed to refresh driver profile:', err);
      throw err;
    }
  };

  const changePassword = async (currentPassword, newPassword) => {
    return await driverAuthService.changePassword(currentPassword, newPassword);
  };

  const updateDriver = (updatedDriver) => {
    setDriver((prev) => {
      const merged = { ...prev, ...updatedDriver };
      localStorage.setItem('smartbus_driver_user', JSON.stringify(merged));
      return merged;
    });
  };

  const value = {
    driver,
    token,
    isAuthenticated: !!token,
    loading,
    login,
    logout,
    refreshProfile,
    changePassword,
    updateDriver,
  };

  return (
    <DriverAuthContext.Provider value={value}>
      {children}
    </DriverAuthContext.Provider>
  );
}

export function useDriverAuth() {
  const context = useContext(DriverAuthContext);
  if (!context) {
    throw new Error('useDriverAuth must be used within a DriverAuthProvider');
  }
  return context;
}

export default DriverAuthContext;

