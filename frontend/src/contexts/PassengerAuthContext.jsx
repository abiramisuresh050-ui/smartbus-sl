import React, { createContext, useContext, useState, useEffect } from 'react';
import passengerAuthService from '../services/passengerAuthService';

const PassengerAuthContext = createContext(null);

export function PassengerAuthProvider({ children }) {
  const [passenger, setPassenger] = useState(passengerAuthService.getStoredUser());
  const [token, setToken] = useState(passengerAuthService.getToken());
  const [loading, setLoading] = useState(true);

  // Validate passenger session on mount
  useEffect(() => {
    async function checkPassengerSession() {
      const storedToken = passengerAuthService.getToken();
      if (storedToken) {
        try {
          const profile = await passengerAuthService.getProfile();
          setPassenger(profile);
          localStorage.setItem('smartbus_passenger_user', JSON.stringify(profile));
        } catch (error) {
          console.warn('Passenger session verification failed:', error);
          await passengerAuthService.logout();
          setPassenger(null);
          setToken(null);
        }
      }
      setLoading(false);
    }
    checkPassengerSession();
  }, []);

  const login = async (identifier, password) => {
    const data = await passengerAuthService.login(identifier, password);
    setToken(data.token);
    setPassenger(data.passenger);
    return data;
  };

  const register = async (passengerData) => {
    const data = await passengerAuthService.register(passengerData);
    setToken(data.token);
    setPassenger(data.passenger);
    return data;
  };

  const logout = async () => {
    await passengerAuthService.logout();
    setPassenger(null);
    setToken(null);
  };

  const refreshProfile = async () => {
    try {
      const profile = await passengerAuthService.getProfile();
      setPassenger(profile);
      localStorage.setItem('smartbus_passenger_user', JSON.stringify(profile));
      return profile;
    } catch (err) {
      console.error('Failed to refresh passenger profile:', err);
      throw err;
    }
  };

  const updatePassenger = (updatedPassenger) => {
    setPassenger((prev) => {
      const merged = { ...prev, ...updatedPassenger };
      localStorage.setItem('smartbus_passenger_user', JSON.stringify(merged));
      return merged;
    });
  };

  const value = {
    passenger,
    token,
    isAuthenticated: !!token,
    loading,
    login,
    register,
    logout,
    refreshProfile,
    updatePassenger,
  };

  return (
    <PassengerAuthContext.Provider value={value}>
      {children}
    </PassengerAuthContext.Provider>
  );
}

export function usePassengerAuth() {
  const context = useContext(PassengerAuthContext);
  if (!context) {
    throw new Error('usePassengerAuth must be used within a PassengerAuthProvider');
  }
  return context;
}

export default PassengerAuthContext;

