import api from './api';

export const rosterService = {
  /**
   * Admin: List driver shift assignments and attendance records with filtering
   */
  async getRoster(params = {}) {
    const response = await api.get('/admin/roster', { params });
    return response.data;
  },

  /**
   * Admin: Get daily roster KPI statistics and shift compliance
   */
  async getRosterStats(date) {
    const response = await api.get('/admin/roster/stats', {
      params: date ? { date } : {}
    });
    return response.data;
  },

  /**
   * Admin: Get specific shift attendance record by id
   */
  async getShiftById(id) {
    const response = await api.get(`/admin/roster/${id}`);
    return response.data;
  },

  /**
   * Admin: Assign a driver to a shift, bus, and route for a specific date
   */
  async assignShift(shiftData) {
    const response = await api.post('/admin/roster/assign', shiftData);
    return response.data;
  },

  /**
   * Admin: Update shift details, status, or timestamps
   */
  async updateShift(id, updateData) {
    const response = await api.put(`/admin/roster/${id}`, updateData);
    return response.data;
  },

  /**
   * Admin: Delete a scheduled shift assignment
   */
  async deleteShift(id) {
    const response = await api.delete(`/admin/roster/${id}`);
    return response.data;
  },

  /**
   * Admin: Auto-generate weekly roster assignments across active fleet
   */
  async bulkGenerateRoster(data) {
    const response = await api.post('/admin/roster/bulk-generate', data);
    return response.data;
  },

  /**
   * Driver: Get active shift assignment, clock-in status, and hours
   */
  async getDriverTodayShift() {
    const response = await api.get('/driver/attendance/today');
    return response.data;
  },

  /**
   * Driver: Cockpit mobile check-in to begin operational shift
   */
  async driverClockIn(data = {}) {
    const response = await api.post('/driver/attendance/clock-in', data);
    return response.data;
  },

  /**
   * Driver: Cockpit check-out to end shift with automated hours and overtime calculation
   */
  async driverClockOut(data = {}) {
    const response = await api.post('/driver/attendance/clock-out', data);
    return response.data;
  },

  /**
   * Driver: View personal shift schedule for current and upcoming days
   */
  async getDriverMyRoster() {
    const response = await api.get('/driver/attendance/my-roster');
    return response.data;
  }
};

