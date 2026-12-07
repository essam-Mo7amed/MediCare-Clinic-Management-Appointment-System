import { createContext, useCallback, useContext, useMemo, useReducer } from 'react';
import { findRole } from '@/app/roles.js';
import { demoData } from '@/data/demo.js';

const DemoContext = createContext(null);

function demoReducer(state, action) {
  if (action.type === 'role/set') return { ...state, role: findRole(action.roleId).id };
  return state;
}

export function DemoProvider({ children }) {
  const [state, dispatch] = useReducer(demoReducer, { role: 'patient' });
  const setRole = useCallback((roleId) => dispatch({ type: 'role/set', roleId }), []);
  const value = useMemo(
    () => ({ role: findRole(state.role), setRole, data: demoData }),
    [setRole, state.role],
  );

  return <DemoContext.Provider value={value}>{children}</DemoContext.Provider>;
}

export function useDemo() {
  const context = useContext(DemoContext);
  if (!context) throw new Error('useDemo must be used within DemoProvider.');
  return context;
}
