import api from './api';

export const adminProfileService = {
  /**
   * Fetch full profile details for the authenticated administrator
   */
  async getProfile() {
    const response = await api.get('/admin/profile');
    return response.data;
  },

  /**
   * Update administrator display name and contact email
   */
  async updateProfile(profileData) {
    const response = await api.put('/admin/profile', profileData);
    return response.data;
  },

  /**
   * Securely rotate administrator password
   */
  async changePassword(passwordData) {
    const response = await api.post('/admin/profile/change-password', passwordData);
    return response.data;
  }
};

