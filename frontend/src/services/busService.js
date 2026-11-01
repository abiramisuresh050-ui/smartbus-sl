import api from './api';

export const busService = {
  /**
   * Fetch all fleet buses with optional search, active status, or route filters
   */
  async getBuses(params = {}) {
    const response = await api.get('/admin/buses', { params });
    return response.data;
  },

  /**
   * Fetch available routes for bus assignment dropdown
   */
  async getAvailableRoutes() {
    const response = await api.get('/admin/buses/routes');
    return response.data;
  },

  /**
   * Fetch a single bus by ID
   */
  async getBusById(id) {
    const response = await api.get(`/admin/buses/${id}`);
    return response.data;
  },

  /**
   * Register a new fleet transit bus
   */
  async createBus(busData) {
    const response = await api.post('/admin/buses', busData);
    return response.data;
  },

  /**
   * Update an existing bus's details or route assignment
   */
  async updateBus(id, busData) {
    const response = await api.put(`/admin/buses/${id}`, busData);
    return response.data;
  },

  /**
   * Delete a bus from the fleet
   */
  async deleteBus(id) {
    const response = await api.delete(`/admin/buses/${id}`);
    return response.data;
  },

  /**
   * Toggle bus active/decommissioned status
   */
  async toggleStatus(id) {
    const response = await api.patch(`/admin/buses/${id}/toggle-status`);
    return response.data;
  },
};

export default busService;

