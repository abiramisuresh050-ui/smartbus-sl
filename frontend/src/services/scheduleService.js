import api from './api';

export const scheduleService = {
  /**
   * Fetch all scheduled trips with optional search, route, status, or direction filters
   */
  async getSchedules(params = {}) {
    const response = await api.get('/admin/schedules', { params });
    return response.data;
  },

  /**
   * Fetch dropdown options (routes, buses, drivers) for schedule creation
   */
  async getOptions() {
    const response = await api.get('/admin/schedules/options');
    return response.data;
  },

  /**
   * Fetch a single schedule by ID
   */
  async getScheduleById(id) {
    const response = await api.get(`/admin/schedules/${id}`);
    return response.data;
  },

  /**
   * Create a new timetable trip schedule
   */
  async createSchedule(scheduleData) {
    const response = await api.post('/admin/schedules', scheduleData);
    return response.data;
  },

  /**
   * Update an existing schedule
   */
  async updateSchedule(id, scheduleData) {
    const response = await api.put(`/admin/schedules/${id}`, scheduleData);
    return response.data;
  },

  /**
   * Quick update schedule status (Scheduled, Active, Completed, Cancelled, Delayed)
   */
  async updateStatus(id, status) {
    const response = await api.patch(`/admin/schedules/${id}/status`, { status });
    return response.data;
  },

  /**
   * Delete a scheduled trip
   */
  async deleteSchedule(id) {
    const response = await api.delete(`/admin/schedules/${id}`);
    return response.data;
  },
};

export default scheduleService;

