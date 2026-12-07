import { useCallback, useContext, useMemo, useReducer } from 'react';
import { findRole } from '@/app/roles.js';
import { DemoContext } from '@/app/DemoContext.js';
import { demoData } from '@/data/demo.js';

function demoReducer(state, action) {
  if (action.type === 'role/set') return { ...state, role: findRole(action.roleId).id };
  if (action.type === 'booking/open') return { ...state, bookingOpen: true };
  if (action.type === 'booking/close') return { ...state, bookingOpen: false };
  if (action.type === 'appointment/add')
    return { ...state, appointments: [action.appointment, ...state.appointments] };
  if (action.type === 'appointment/update') {
    return {
      ...state,
      appointments: state.appointments.map((appointment) =>
        appointment.ref === action.ref ? { ...appointment, ...action.changes } : appointment,
      ),
    };
  }
  return state;
}

export function DemoProvider({ children }) {
  const [state, dispatch] = useReducer(demoReducer, {
    role: 'patient',
    bookingOpen: false,
    appointments: demoData.appointments,
  });
  const setRole = useCallback((roleId) => dispatch({ type: 'role/set', roleId }), []);
  const openBooking = useCallback(() => dispatch({ type: 'booking/open' }), []);
  const closeBooking = useCallback(() => dispatch({ type: 'booking/close' }), []);
  const addAppointment = useCallback(
    (appointment) => dispatch({ type: 'appointment/add', appointment }),
    [],
  );
  const updateAppointment = useCallback(
    (ref, changes) => dispatch({ type: 'appointment/update', ref, changes }),
    [],
  );
  const value = useMemo(
    () => ({
      role: findRole(state.role),
      setRole,
      data: demoData,
      appointments: state.appointments,
      bookingOpen: state.bookingOpen,
      openBooking,
      closeBooking,
      addAppointment,
      updateAppointment,
    }),
    [
      setRole,
      state.role,
      state.appointments,
      state.bookingOpen,
      openBooking,
      closeBooking,
      addAppointment,
      updateAppointment,
    ],
  );

  return <DemoContext.Provider value={value}>{children}</DemoContext.Provider>;
}

export function useDemo() {
  const context = useContext(DemoContext);
  if (!context) throw new Error('useDemo must be used within DemoProvider.');
  return context;
}
