import api from './api';

export const simulationService = {
  /**
   * Get real-time fleet simulation status, scenario, and active buses
   */
  async getStatus() {
    const response = await api.get('/admin/simulation/status');
    return response.data;
  },

  /**
   * Start continuous background fleet simulation loop
   * @param {number} [intervalSeconds=3]
   * @param {string} [scenario='Normal']
   */
  async start(intervalSeconds = 3, scenario = 'Normal') {
    const response = await api.post('/admin/simulation/start', {
      intervalSeconds,
      scenario,
    });
    return response.data;
  },

  /**
   * Pause continuous fleet simulation loop
   */
  async stop() {
    const response = await api.post('/admin/simulation/stop');
    return response.data;
  },

  /**
   * Manually execute 1 simulation tick along route waypoints
   * @param {string} [scenario]
   */
  async stepTick(scenario = null) {
    const response = await api.post('/admin/simulation/tick', { scenario });
    return response.data;
  },

  /**
   * Switch active simulation scenario
   * @param {'Normal' | 'MorningPeakRush' | 'EveningPeakRush' | 'SevereCongestion' | 'HeavyRain' | 'BreakdownAlert'} scenario
   */
  async setScenario(scenario) {
    const response = await api.post('/admin/simulation/scenario', { scenario });
    return response.data;
  },

  /**
   * Reset bus fleet positions staggered evenly across route stations
   */
  async resetFleet() {
    const response = await api.post('/admin/simulation/reset');
    return response.data;
  },
};

export default simulationService;

