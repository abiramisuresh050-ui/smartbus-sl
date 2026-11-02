import api from './api';

const passengerTransitService = {
  /**
   * Search stops by keyword or query nearest stops by GPS coordinates
   */
  searchStops: async ({ search = '', lat = null, lng = null, limit = 30 } = {}) => {
    const params = new URLSearchParams();
    if (search) params.append('search', search);
    if (lat !== null && lat !== undefined) params.append('lat', lat);
    if (lng !== null && lng !== undefined) params.append('lng', lng);
    if (limit) params.append('limit', limit);

    const res = await api.get(`/passenger/transit/stops?${params.toString()}`);
    return res.data;
  },

  /**
   * Find matching transit corridors between origin and destination stops
   */
  findRoutes: async ({
    originStopId = null,
    originQuery = null,
    destinationStopId = null,
    destinationQuery = null,
    maxResults = 10,
  } = {}) => {
    const params = new URLSearchParams();
    if (originStopId) params.append('originStopId', originStopId);
    if (originQuery) params.append('originQuery', originQuery);
    if (destinationStopId) params.append('destinationStopId', destinationStopId);
    if (destinationQuery) params.append('destinationQuery', destinationQuery);
    if (maxResults) params.append('maxResults', maxResults);

    const res = await api.get(`/passenger/transit/find-routes?${params.toString()}`);
    return res.data;
  },

  /**
   * Get live telemetry and stop progression ETAs for a specific bus
   */
  getBusLiveTracking: async (busId) => {
    const res = await api.get(`/passenger/transit/buses/${encodeURIComponent(busId)}/live`);
    return res.data;
  },

  /**
   * Get complete corridor waypoints and active buses for map view
   */
  getRouteLiveMap: async (routeId) => {
    const res = await api.get(`/passenger/transit/routes/${encodeURIComponent(routeId)}/live-map`);
    return res.data;
  },

  /**
   * Get station arrivals board for a stop with countdown ETAs
   */
  getStationArrivals: async (stopId) => {
    const res = await api.get(`/passenger/transit/stops/${encodeURIComponent(stopId)}/arrivals`);
    return res.data;
  },

  /**
   * Get commuter favorites
   */
  getFavorites: async () => {
    const res = await api.get('/passenger/transit/favorites');
    return res.data;
  },

  /**
   * Add a route or station to commuter favorites
   */
  addFavorite: async ({ type = 'Route', routeId = null, stopId = null, customLabel = null }) => {
    const res = await api.post('/passenger/transit/favorites', {
      type,
      routeId,
      stopId,
      customLabel,
    });
    return res.data;
  },

  /**
   * Delete a bookmark from favorites
   */
  deleteFavorite: async (id) => {
    const res = await api.delete(`/passenger/transit/favorites/${id}`);
    return res.data;
  },

  /**
   * Retrieve active public transit service alerts and road notices
   */
  getPublicAlerts: async (routeId = null) => {
    const params = routeId ? { routeId } : {};
    const res = await api.get('/passenger/transit/alerts', { params });
    return res.data;
  },
};

export default passengerTransitService;

