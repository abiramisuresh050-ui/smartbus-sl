import api from './api';

export const passengerManagementService = {
  /**
   * Admin: List registered passengers with optional search and status filtering
   */
  async getAllPassengers(params = {}) {
    const response = await api.get('/admin/passengers', { params });
    return response.data;
  },

  /**
   * Admin: Retrieve commuter aggregate metrics and wallet float pool
   */
  async getStats() {
    const response = await api.get('/admin/passengers/stats');
    return response.data;
  },

  /**
   * Admin: Retrieve detailed commuter account, travel tickets, and wallet audit ledger
   */
  async getPassengerById(id) {
    const response = await api.get(`/admin/passengers/${id}`);
    return response.data;
  },

  /**
   * Admin: Suspend or reactivate a passenger account
   */
  async toggleStatus(id) {
    const response = await api.patch(`/admin/passengers/${id}/toggle-status`);
    return response.data;
  },

  /**
   * Admin: Credit or debit commuter transit wallet with an administrative audit log
   */
  async adjustWallet(id, data) {
    const response = await api.post(`/admin/passengers/${id}/adjust-wallet`, data);
    return response.data;
  }
};

export default passengerManagementService;

