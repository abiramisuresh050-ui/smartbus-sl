import api from './api';

export const trackingService = {
  /**
   * Fetch live fleet telemetry (GPS coordinates, speed, occupancy, and driver info)
   */
  async getLiveTelemetry(params = {}) {
    const response = await api.get('/admin/tracking/live', { params });
    return response.data;
  },

  /**
   * Fetch route corridor lines and ordered waypoint station coordinates for map overlays
   */
  async getCorridors() {
    const response = await api.get('/admin/tracking/corridors');
    return response.data;
  },

  /**
   * Fetch GPS breadcrumb trail history for a specific bus
   */
  async getBusHistory(busId) {
    const response = await api.get(`/admin/tracking/buses/${busId}/history`);
    return response.data;
  },

  /**
   * Ingest a real-time GPS coordinate and speed reading for a bus
   */
  async ingestPing(pingData) {
    const response = await api.post('/admin/tracking/ping', pingData);
    return response.data;
  },

  /**
   * Trigger simulated movement step along route waypoints (for interactive testing & demo)
   */
  async advanceSimulation() {
    const response = await api.post('/admin/tracking/simulate-step');
    return response.data;
  },
};

export default trackingService;

