import api from './api';

export const authService = {
  /**
   * Authenticate admin using username/email and password
   */
  async login(usernameOrEmail, password) {
    const response = await api.post('/admin/auth/login', {
      usernameOrEmail,
      password,
    });
    const { token, admin } = response.data;

    if (token) {
      localStorage.setItem('smartbus_admin_token', token);
      localStorage.setItem('smartbus_admin_user', JSON.stringify(admin));
    }

    return response.data;
  },

  /**
   * Fetch current authenticated admin profile
   */
  async getProfile() {
    const response = await api.get('/admin/auth/me');
    return response.data;
  },

  /**
   * Check backend health and admin table status
   */
  async getStatus() {
    const response = await api.get('/admin/status');
    return response.data;
  },

  /**
   * Clear session credentials
   */
  logout() {
    localStorage.removeItem('smartbus_admin_token');
    localStorage.removeItem('smartbus_admin_user');
  },

  /**
   * Get cached token
   */
  getToken() {
    return localStorage.getItem('smartbus_admin_token');
  },

  /**
   * Get cached admin object
   */
  getStoredUser() {
    const userStr = localStorage.getItem('smartbus_admin_user');
    if (!userStr) return null;
    try {
      return JSON.parse(userStr);
    } catch {
      return null;
    }
  },
};

