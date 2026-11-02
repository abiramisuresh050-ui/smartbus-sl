import api from './api';

export const analyticsService = {
  /**
   * Executive high-level operational KPIs:
   * Total passengers, revenue, fleet utilization, average speed, occupancy rate, OTP%
   */
  async getOverview() {
    const response = await api.get('/admin/analytics/overview');
    return response.data;
  },

  /**
   * Corridor crowding analytics, congestion levels, crowd distribution, and station bottlenecks
   * @param {string} [routeId] - Optional route ID filter
   */
  async getCrowdingHeatmaps(routeId = null) {
    const params = routeId ? { routeId } : {};
    const response = await api.get('/admin/analytics/crowding-heatmaps', { params });
    return response.data;
  },

  /**
   * Hourly peak passenger boarding curves (06:00 to 22:00) with peak period flags
   */
  async getPeakHourlyLoad() {
    const response = await api.get('/admin/analytics/peak-hourly-load');
    return response.data;
  },

  /**
   * Financial & ticketing revenue breakdown (daily trend, route share, payment categories, ticket types)
   * @param {'today' | '7d' | '30d'} [period='7d']
   */
  async getRevenueBreakdown(period = '7d') {
    const response = await api.get('/admin/analytics/revenue-breakdown', { params: { period } });
    return response.data;
  },

  /**
   * Driver shift compliance, on-time performance rates, and passenger throughput
   */
  async getDriverCompliance() {
    const response = await api.get('/admin/analytics/driver-compliance');
    return response.data;
  },
};

export default analyticsService;

