import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { useAuth } from './AuthProvider.jsx';

const NotificationContext = createContext(null);

export const useNotifications = () => useContext(NotificationContext);

export function NotificationProvider({ children }) {
  const { session, request } = useAuth();
  const [state, setState] = useState({
    unreadCount: 0,
    items: [],
    loading: false,
    error: '',
    connected: false,
  });

  const reload = useCallback(async () => {
    if (!session?.token) return;
    setState((prev) => ({ ...prev, loading: true, error: '' }));
    try {
      const data = await request('/notifications');
      setState((prev) => ({
        ...prev,
        unreadCount: data.unreadCount,
        items: data.items,
        loading: false,
        error: '',
      }));
    } catch (err) {
      setState((prev) => ({ ...prev, loading: false, error: err.message }));
    }
  }, [session?.token, request]);

  useEffect(() => {
    if (!session?.token) {
      setState({ unreadCount: 0, items: [], loading: false, error: '', connected: false });
      return undefined;
    }

    let active = true;
    reload();

    const connection = new HubConnectionBuilder()
      .withUrl('/api/hubs/notifications', {
        accessTokenFactory: () => session.token,
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('NotificationReceived', (item) => {
      if (!active) return;
      setState((prev) => {
        if (prev.items.some((x) => x.id === item.id)) return prev;
        return {
          ...prev,
          unreadCount: prev.unreadCount + (item.isRead ? 0 : 1),
          items: [item, ...prev.items],
        };
      });
    });

    connection.onreconnected(() => {
      if (active) reload();
    });

    connection.onclose(() => {
      if (active) setState((prev) => ({ ...prev, connected: false }));
    });

    connection
      .start()
      .then(() => {
        if (active) setState((prev) => ({ ...prev, connected: true }));
      })
      .catch(() => {
        if (active) setState((prev) => ({ ...prev, connected: false }));
      });

    return () => {
      active = false;
      connection.stop().catch(() => {});
    };
  }, [session?.token, reload]);

  const markRead = useCallback(
    async (id) => {
      const res = await request(`/notifications/${id}/read`, { method: 'POST' });
      setState((prev) => ({
        ...prev,
        unreadCount: res.unreadCount,
        items: prev.items.map((x) => (x.id === id ? res.item : x)),
      }));
    },
    [request],
  );

  const markAllRead = useCallback(async () => {
    const res = await request('/notifications/read-all', { method: 'POST' });
    setState((prev) => ({
      ...prev,
      unreadCount: res.unreadCount,
      items: prev.items.map((x) => ({
        ...x,
        isRead: true,
        readUtc: x.readUtc || new Date().toISOString(),
      })),
    }));
  }, [request]);

  return (
    <NotificationContext.Provider value={{ ...state, reload, markRead, markAllRead }}>
      {children}
    </NotificationContext.Provider>
  );
}
