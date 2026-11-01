import api from './api';

export const passengerAuthService = {
  /**
   * Log in commuter with Email, Mobile Phone, or NIC and Password
   */
  async login(identifier, password) {
    const response = await api.post('/passenger/auth/login', { identifier, password });
    const { token, passenger } = response.data;

    if (token) {
      localStorage.setItem('smartbus_passenger_token', token);
      localStorage.setItem('smartbus_passenger_user', JSON.stringify(passenger));
    }

    return response.data;
  },

  /**
   * Register a new public transit passenger / customer account
   */
  async register(passengerData) {
    const response = await api.post('/passenger/auth/register', passengerData);
    const { token, passenger } = response.data;

    if (token) {
      localStorage.setItem('smartbus_passenger_token', token);
      localStorage.setItem('smartbus_passenger_user', JSON.stringify(passenger));
    }

    return response.data;
  },

  /**
   * Fetch current authenticated passenger profile
   */
  async getProfile() {
    const response = await api.get('/passenger/auth/me');
    return response.data;
  },

  /**
   * Sign out passenger session
   */
  async logout() {
    try {
      await api.post('/passenger/auth/logout');
    } catch {
      // Ignore network or token expiration on sign out
    } finally {
      localStorage.removeItem('smartbus_passenger_token');
      localStorage.removeItem('smartbus_passenger_user');
    }
  },

  /**
   * Get cached passenger JWT token
   */
  getToken() {
    return localStorage.getItem('smartbus_passenger_token');
  },

  /**
   * Get cached passenger profile
   */
  getStoredUser() {
    const stored = localStorage.getItem('smartbus_passenger_user');
    if (!stored) return null;
    try {
      return JSON.parse(stored);
    } catch {
      return null;
    }
  },
};

export default passengerAuthService;
