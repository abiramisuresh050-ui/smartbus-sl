import api from './api';

export const driverAuthService = {
  /**
   * Authenticate driver using Driver ID, NIC, or Email and password
   */
  async login(identifier, password) {
    const response = await api.post('/driver/auth/login', {
      identifier,
      password,
    });
    const { token, driver } = response.data;

    if (token) {
      localStorage.setItem('smartbus_driver_token', token);
      localStorage.setItem('smartbus_driver_user', JSON.stringify(driver));
    }

    return response.data;
  },

  /**
   * Fetch current authenticated driver profile and assigned fleet bus/route
   */
  async getProfile() {
    const response = await api.get('/driver/auth/me');
    return response.data;
  },

  /**
   * Sign out driver session
   */
  async logout() {
    try {
      await api.post('/driver/auth/logout');
    } catch (err) {
      // Ignore network errors on logout
      console.warn('Backend logout notification skipped:', err);
    } finally {
      localStorage.removeItem('smartbus_driver_token');
      localStorage.removeItem('smartbus_driver_user');
    }
  },

  /**
   * Self-service password change
   */
  async changePassword(currentPassword, newPassword) {
    const response = await api.post('/driver/auth/change-password', {
      currentPassword,
      newPassword,
    });
    return response.data;
  },

  /**
   * Get cached driver token
   */
  getToken() {
    return localStorage.getItem('smartbus_driver_token');
  },

  /**
   * Get cached driver user
   */
  getStoredUser() {
    const stored = localStorage.getItem('smartbus_driver_user');
    if (!stored) return null;
    try {
      return JSON.parse(stored);
    } catch {
      return null;
    }
  },
};

export default driverAuthService;

