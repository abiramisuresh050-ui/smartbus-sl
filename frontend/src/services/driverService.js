import api from './api';

export const driverService = {
  /**
   * Fetch all drivers with optional search, active status, or bus filters
   */
  async getDrivers(params = {}) {
    const response = await api.get('/admin/drivers', { params });
    return response.data;
  },

  /**
   * Fetch a single driver by ID
   */
  async getDriverById(id) {
    const response = await api.get(`/admin/drivers/${id}`);
    return response.data;
  },

  /**
   * Register a new driver
   */
  async createDriver(driverData) {
    const response = await api.post('/admin/drivers', driverData);
    return response.data;
  },

  /**
   * Update an existing driver's details
   */
  async updateDriver(id, driverData) {
    const response = await api.put(`/admin/drivers/${id}`, driverData);
    return response.data;
  },

  /**
   * Delete a driver record
   */
  async deleteDriver(id) {
    const response = await api.delete(`/admin/drivers/${id}`);
    return response.data;
  },

  /**
   * Toggle driver active status
   */
  async toggleStatus(id) {
    const response = await api.patch(`/admin/drivers/${id}/toggle-status`);
    return response.data;
  },

  /**
   * Get available fleet buses for assignment dropdown
   */
  async getAvailableBuses() {
    const response = await api.get('/admin/drivers/buses');
    return response.data;
  },
};

export default driverService;

