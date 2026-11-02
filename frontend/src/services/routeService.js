import api from './api';

export const routeService = {
  /**
   * Fetch all transit routes with optional search and sort
   */
  async getRoutes(params = {}) {
    const response = await api.get('/admin/routes', { params });
    return response.data;
  },

  /**
   * Fetch a single route by ID including ordered stops and assigned buses
   */
  async getRouteById(id) {
    const response = await api.get(`/admin/routes/${id}`);
    return response.data;
  },

  /**
   * Create a new transit route corridor
   */
  async createRoute(routeData) {
    const response = await api.post('/admin/routes', routeData);
    return response.data;
  },

  /**
   * Update an existing route
   */
  async updateRoute(id, routeData) {
    const response = await api.put(`/admin/routes/${id}`, routeData);
    return response.data;
  },

  /**
   * Delete a route and cascade-remove its waypoint stops
   */
  async deleteRoute(id) {
    const response = await api.delete(`/admin/routes/${id}`);
    return response.data;
  },

  /**
   * Add a waypoint stop to a route
   */
  async addStop(routeId, stopData) {
    const response = await api.post(`/admin/routes/${routeId}/stops`, stopData);
    return response.data;
  },

  /**
   * Update a waypoint stop's details or sequence
   */
  async updateStop(routeId, stopId, stopData) {
    const response = await api.put(`/admin/routes/${routeId}/stops/${stopId}`, stopData);
    return response.data;
  },

  /**
   * Delete a waypoint stop from a route
   */
  async deleteStop(routeId, stopId) {
    const response = await api.delete(`/admin/routes/${routeId}/stops/${stopId}`);
    return response.data;
  },

  /**
   * Reorder waypoint stops along a route
   */
  async reorderStops(routeId, stopIds) {
    const response = await api.put(`/admin/routes/${routeId}/stops/reorder`, { stopIds });
    return response.data;
  },
};

export default routeService;

