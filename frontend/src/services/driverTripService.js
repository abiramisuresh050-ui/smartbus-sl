import api from './api';

export const driverTripService = {
  /**
   * Fetch currently active shift trip for driver
   */
  async getCurrentTrip() {
    const response = await api.get('/driver/trips/current');
    return response.data;
  },

  /**
   * Fetch today's scheduled timetable trips assigned to the driver/bus
   */
  async getSchedules() {
    const response = await api.get('/driver/trips/schedule');
    return response.data;
  },

  /**
   * Start a scheduled shift trip
   */
  async startTrip(scheduleId) {
    const response = await api.post(`/driver/trips/${scheduleId}/start`);
    return response.data;
  },

  /**
   * Advance vehicle progression to the next waypoint stop
   */
  async advanceStop(scheduleId) {
    const response = await api.post(`/driver/trips/${scheduleId}/advance-stop`);
    return response.data;
  },

  /**
   * Record passenger boarding / alighting counts (+In / -Out)
   */
  async recordPassengerCount(scheduleId, inCount, outCount) {
    const response = await api.post(`/driver/trips/${scheduleId}/passenger-count`, {
      inCount,
      outCount,
    });
    return response.data;
  },

  /**
   * Ingest device GPS coordinates from driver's mobile device
   */
  async updateGps(scheduleId, latitude, longitude, speedKmh) {
    const response = await api.post(`/driver/trips/${scheduleId}/gps`, {
      latitude,
      longitude,
      speedKmh,
    });
    return response.data;
  },

  /**
   * Complete active trip
   */
  async completeTrip(scheduleId) {
    const response = await api.post(`/driver/trips/${scheduleId}/complete`);
    return response.data;
  },
};

export default driverTripService;

