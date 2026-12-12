import api from './api';

/**
 * Service for edge IoT telemetry, camera-driven crowd analysis,
 * and bus occupancy calibration in SmartBus SL.
 */
export const telemetryService = {
  /**
   * Query the latest real-time passenger occupancy and crowd classification for a bus
   */
  async getBusOccupancy(busId) {
    const response = await api.get(`/buses/${encodeURIComponent(busId)}/occupancy`);
    return response.data;
  },

  /**
   * Ingest passenger crowd telemetry from edge vision or mobile node
   */
  async sendOccupancyTelemetry(busId, telemetryData) {
    const response = await api.post(`/buses/${encodeURIComponent(busId)}/occupancy`, telemetryData);
    return response.data;
  },

  /**
   * Ingest device GPS coordinates and speed
   */
  async sendLocationTelemetry(busId, locationData) {
    const response = await api.post(`/buses/${encodeURIComponent(busId)}/location`, locationData);
    return response.data;
  },

  /**
   * Reset bus passenger count to 0 at route terminal (or via driver/admin calibration)
   */
  async resetBusOccupancy(busId) {
    const response = await api.post(`/buses/${encodeURIComponent(busId)}/reset-occupancy`);
    return response.data;
  },
};

export default telemetryService;

