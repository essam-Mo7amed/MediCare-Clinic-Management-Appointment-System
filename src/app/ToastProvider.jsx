import { useCallback, useMemo, useReducer, useRef } from 'react';
import { ToastContext } from '@/app/ToastContext.js';

function toastReducer(state, action) {
  if (action.type === 'toast/add') return [...state, action.toast];
  if (action.type === 'toast/remove') return state.filter((toast) => toast.id !== action.id);
  return state;
}

export function ToastProvider({ children }) {
  const [toasts, dispatch] = useReducer(toastReducer, []);
  const nextId = useRef(0);
  const showToast = useCallback((message, tone = 'info') => {
    dispatch({ type: 'toast/add', toast: { id: ++nextId.current, message, tone } });
  }, []);
  const dismissToast = useCallback((id) => dispatch({ type: 'toast/remove', id }), []);
  const value = useMemo(
    () => ({ toasts, showToast, dismissToast }),
    [toasts, showToast, dismissToast],
  );

  return <ToastContext.Provider value={value}>{children}</ToastContext.Provider>;
}
