import axios from 'axios';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || '/api/v1',
  headers: { 'Content-Type': 'application/json' },
  withCredentials: true,
});

// Subscribers (e.g. App) are notified on access-denied responses so the app can
// show a clear message and/or route to /unauthorized. Users unsubscribe on unmount.
const accessDeniedHandlers = new Set();
export function onAccessDenied(handler) {
  accessDeniedHandlers.add(handler);
  return () => accessDeniedHandlers.delete(handler);
}

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('accessToken');
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(
  (res) => res,
  async (error) => {
    const original = error.config;

    // 403 Access Denied: never log the user out. Notify the app so it can show
    // a clear access-denied message and/or redirect to /unauthorized.
    if (error.response?.status === 403) {
      const message = error.response?.data?.message
        || 'Access denied: you do not have permission to perform this action.';
      accessDeniedHandlers.forEach((h) => { try { h(message); } catch { /* never break interceptor flow */ } });
      return Promise.reject(error);
    }

    // 401 Unauthorized: try rotating the refresh token exactly once per request.
    // `_retry` prevents infinite refresh loops; the /refresh endpoint itself is
    // never retried. If the refresh token is expired or invalid, clear the
    // session and send the user to login.
    const url = typeof original?.url === 'string' ? original.url : '';
    const isAuthCall = url.includes('/auth/login') || url.includes('/auth/refresh') || url.includes('/auth/register');
    if (error.response?.status === 401 && !original._retry && !isAuthCall) {
      original._retry = true;
      try {
        const r = await axios.post((import.meta.env.VITE_API_URL || '/api/v1') + '/auth/refresh', {}, { withCredentials: true });
        localStorage.setItem('accessToken', r.data.accessToken);
        original.headers.Authorization = `Bearer ${r.data.accessToken}`;
        return api(original);
      } catch (e) {
        localStorage.removeItem('accessToken');
        localStorage.removeItem('user');
        // Preserve where the user was so login can return them there.
        const here = window.location.pathname + window.location.search;
        const next = here && here !== '/login' ? `?next=${encodeURIComponent(here)}` : '';
        window.location.href = '/login' + next;
      }
    }
    return Promise.reject(error);
  }
);

export default api;
