import api from './api';

export const incidentService = {
  /**
   * Query all transit incidents with optional filters (status, severity, routeId)
   */
  async getIncidents(params = {}) {
    const response = await api.get('/admin/incidents', { params });
    return response.data;
  },

  /**
   * Get specific incident details
   */
  async getIncidentById(id) {
    const response = await api.get(`/admin/incidents/${id}`);
    return response.data;
  },

  /**
   * Admin logs a new transit incident or public passenger disruption notice
   */
  async createIncident(incidentData) {
    const response = await api.post('/admin/incidents', incidentData);
    return response.data;
  },

  /**
   * Update incident status, resolution notes, or broadcast parameters
   */
  async updateIncident(id, updateData) {
    const response = await api.put(`/admin/incidents/${id}`, updateData);
    return response.data;
  },

  /**
   * Delete or archive transit incident
   */
  async deleteIncident(id) {
    const response = await api.delete(`/admin/incidents/${id}`);
    return response.data;
  },

  /**
   * Driver triggers one-touch emergency SOS panic distress signal
   */
  async triggerSos(sosData = {}) {
    const response = await api.post('/driver/incidents/sos', sosData);
    return response.data;
  },

  /**
   * Driver files operational incident report (breakdown, delay, accident)
   */
  async reportDriverIncident(reportData) {
    const response = await api.post('/driver/incidents/report', reportData);
    return response.data;
  },
};

export default incidentService;

