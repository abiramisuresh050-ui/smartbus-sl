import axios from 'axios';

// In HTTPS mode calls go through the Vite proxy: an HTTPS page may not call the HTTP backend,
// and "localhost" on a phone would mean the phone itself.
const API_BASE_URL = import.meta.env.VITE_HTTPS
  ? '/api'
  : import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000/api';

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor: Attach JWT token based on context (driver vs admin vs passenger)
api.interceptors.request.use(
  (config) => {
    const isDriverRequest =
      (config.url && config.url.includes('/driver/')) ||
      (typeof window !== 'undefined' && window.location.pathname.startsWith('/driver'));

    const isPassengerRequest =
      (config.url && config.url.includes('/passenger/')) ||
      (typeof window !== 'undefined' &&
        (window.location.pathname.startsWith('/passenger') ||
          window.location.pathname === '/register' ||
          window.location.pathname === '/'));

    const driverToken = localStorage.getItem('smartbus_driver_token');
    const adminToken = localStorage.getItem('smartbus_admin_token');
    const passengerToken = localStorage.getItem('smartbus_passenger_token');

    let token = adminToken;
    if (isDriverRequest) {
      token = driverToken || adminToken;
    } else if (isPassengerRequest) {
      token = passengerToken || adminToken;
    }

    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor: Handle 401 Unauthorized globally for admin, driver, or passenger sessions
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response && error.response.status === 401 && typeof window !== 'undefined') {
      const currentPath = window.location.pathname;

      if (currentPath.startsWith('/admin') && currentPath !== '/admin/login') {
        localStorage.removeItem('smartbus_admin_token');
        localStorage.removeItem('smartbus_admin_user');
        window.location.href = '/admin/login';
      } else if (currentPath.startsWith('/driver') && currentPath !== '/driver/login') {
        localStorage.removeItem('smartbus_driver_token');
        localStorage.removeItem('smartbus_driver_user');
        window.location.href = '/driver/login';
      } else if (currentPath.startsWith('/passenger')) {
        localStorage.removeItem('smartbus_passenger_token');
        localStorage.removeItem('smartbus_passenger_user');
      }
    }
    return Promise.reject(error);
  }
);

export default api;
