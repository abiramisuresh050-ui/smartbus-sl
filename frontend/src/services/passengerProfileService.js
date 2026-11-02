import api from './api';

export const passengerProfileService = {
  /**
   * Fetch full commuter profile and live transit pass details
   */
  async getProfile() {
    const response = await api.get('/passenger/profile');
    return response.data;
  },

  /**
   * Update passenger name, mobile phone, email, and NIC
   */
  async updateProfile(profileData) {
    const response = await api.put('/passenger/profile', profileData);
    return response.data;
  },

  /**
   * Securely rotate commuter account password
   */
  async changePassword(passwordData) {
    const response = await api.post('/passenger/profile/change-password', passwordData);
    return response.data;
  }
};

export default passengerProfileService;

