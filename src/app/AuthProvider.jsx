import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { api } from '@/logic/api.js';
import { identity } from '@/logic/access.js';

const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);
export function AuthProvider({ children }) {
  const [{ session, expired }, setAuth] = useState({ session: null, expired: false });
  const logout = useCallback(() => setAuth({ session: null, expired: false }), []);
  const invalidate = useCallback(
    (token) =>
      setAuth((current) =>
        current.session?.token === token ? { session: null, expired: true } : current,
      ),
    [],
  );
  useEffect(() => {
    if (!session) return;
    const timer = setTimeout(
      () => invalidate(session.token),
      Math.max(0, session.expires - Date.now()),
    );
    return () => clearTimeout(timer);
  }, [session, invalidate]);
  async function login(email, password) {
    const next = identity(await api('/Auth/login', { method: 'POST', body: { email, password } }));
    setAuth({ session: next, expired: false });
    return next;
  }
  const request = useCallback(
    (path, options) => api(path, { ...options, token: session?.token, onUnauthorized: invalidate }),
    [session, invalidate],
  );
  return (
    <AuthContext.Provider value={{ session, expired, login, logout, request }}>
      {children}
    </AuthContext.Provider>
  );
}
