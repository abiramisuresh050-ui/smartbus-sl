import api from './api';

export const driverProfileService = {
  /**
   * Fetch full profile details for the authenticated transit driver
   */
  async getProfile() {
    const response = await api.get('/driver/profile');
    return response.data;
  },

  /**
   * Update driver contact phone number and notification email
   */
  async updateProfile(profileData) {
    const response = await api.put('/driver/profile', profileData);
    return response.data;
  },

  /**
   * Securely rotate driver shift password
   */
  async changePassword(passwordData) {
    const response = await api.post('/driver/profile/change-password', passwordData);
    return response.data;
  }
};

export default driverProfileService;

