import { createContext, useContext, useState, useEffect } from 'react';
import api from '../services/api';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const bootstrap = async () => {
      const token = localStorage.getItem('accessToken');
      if (!token) { if (!cancelled) setLoading(false); return; }
      try {
        // Always re-read the role from the backend; localStorage is only a cache.
        const r = await api.get('/auth/me');
        if (cancelled) return;
        localStorage.setItem('user', JSON.stringify(r.data));
        setUser(r.data);
      } catch {
        if (cancelled) return;
        const stillHasToken = localStorage.getItem('accessToken');
        const stored = localStorage.getItem('user');
        if (!stillHasToken || !stored) { localStorage.removeItem('user'); setUser(null); }
        else { try { setUser(JSON.parse(stored)); } catch { localStorage.clear(); setUser(null); } }
      } finally {
        if (!cancelled) setLoading(false);
      }
    };
    bootstrap();
    return () => { cancelled = true; };
  }, []);

  const login = async (email, password) => {
    const r = await api.post('/auth/login', { email, password });
    localStorage.setItem('accessToken', r.data.accessToken);
    localStorage.setItem('user', JSON.stringify(r.data.user));
    setUser(r.data.user);
    return r.data;
  };

  const registerBusiness = async (payload) => {
    const r = await api.post('/auth/register-business', payload);
    localStorage.setItem('accessToken', r.data.accessToken);
    localStorage.setItem('user', JSON.stringify(r.data.user));
    setUser(r.data.user);
    return r.data;
  };

  const logout = async () => {
    try { await api.post('/auth/logout', {}); } catch (e) {}
    localStorage.removeItem('accessToken');
    localStorage.removeItem('user');
    setUser(null);
  };

  const hasRole = (...roles) => user?.roles?.some(r => roles.includes(r)) ?? false;

  return (
    <AuthContext.Provider value={{ user, loading, login, registerBusiness, logout, hasRole }}>
      {children}
    </AuthContext.Provider>
  );
}

export const useAuth = () => useContext(AuthContext);
