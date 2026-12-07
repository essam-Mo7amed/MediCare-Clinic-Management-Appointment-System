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
    const changedAppointment = state.appointments.find((appointment) => appointment.ref === action.ref);
    const releasesFollowup = ['Cancelled', 'No-show', 'Arrived but not seen'].includes(action.changes.status);
    return {
      ...state,
      appointments: state.appointments.map((appointment) =>
        appointment.ref === action.ref ? { ...appointment, ...action.changes } : appointment,
      ),
      followups: releasesFollowup && changedAppointment?.followupRef
        ? state.followups.map((item) => item.ref === changedAppointment.followupRef ? { ...item, status: 'Available' } : item)
        : state.followups,
    };
  }
  if (action.type === 'followup/add') return { ...state, followups: [...state.followups, action.followup] };
  if (action.type === 'followup/update') {
    return { ...state, followups: state.followups.map((item) => item.ref === action.ref ? { ...item, ...action.changes } : item) };
  }
  if (action.type === 'visit/update') {
    const visitExists = state.visits.some((visit) => visit.appointmentRef === action.appointmentRef);
    return {
      ...state,
      visits: visitExists
        ? state.visits.map((visit) =>
            visit.appointmentRef === action.appointmentRef ? { ...visit, ...action.changes } : visit,
          )
        : [...state.visits, { appointmentRef: action.appointmentRef, ...action.changes }],
    };
  }
  if (action.type === 'clinical/update') {
    const recordExists = state.clinicalRecords.some((record) => record.appointmentRef === action.appointmentRef);
    return {
      ...state,
      clinicalRecords: recordExists
        ? state.clinicalRecords.map((record) =>
            record.appointmentRef === action.appointmentRef ? { ...record, ...action.changes } : record,
          )
        : [...state.clinicalRecords, { appointmentRef: action.appointmentRef, ...action.changes }],
    };
  }
  if (action.type === 'impact/fresh') return { ...state, impactFresh: action.value };
  if (action.type === 'finance/collection') {
    return {
      ...state,
      finance: {
        ...state.finance,
        collection: state.finance.collection + action.amount,
        collections: [...state.finance.collections, action.entry],
      },
    };
  }
  if (action.type === 'finance/refund') {
    return {
      ...state,
      finance: {
        ...state.finance,
        refund: state.finance.refund + action.amount,
        refunds: [...state.finance.refunds, action.entry],
      },
    };
  }
  if (action.type === 'contact/update') {
    return {
      ...state,
      contacts: state.contacts.map((contact, index) => (index === action.index ? { ...contact, ...action.changes } : contact)),
    };
  }
  if (action.type === 'contact/add') return { ...state, contacts: [...state.contacts, action.contact] };
  return state;
}

export function DemoProvider({ children }) {
  const [state, dispatch] = useReducer(demoReducer, {
    role: 'patient',
    bookingOpen: false,
    appointments: demoData.appointments,
    visits: demoData.visits,
    clinicalRecords: demoData.clinicalRecords,
    followups: demoData.followups,
    finance: demoData.finance,
    contacts: demoData.contacts,
    impactFresh: false,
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
  const updateVisit = useCallback(
    (appointmentRef, changes) => dispatch({ type: 'visit/update', appointmentRef, changes }),
    [],
  );
  const updateClinicalRecord = useCallback(
    (appointmentRef, changes) => dispatch({ type: 'clinical/update', appointmentRef, changes }),
    [],
  );
  const addFollowup = useCallback((followup) => dispatch({ type: 'followup/add', followup }), []);
  const updateFollowup = useCallback((ref, changes) => dispatch({ type: 'followup/update', ref, changes }), []);
  const setImpactFresh = useCallback((value) => dispatch({ type: 'impact/fresh', value }), []);
  const recordCollection = useCallback((entry) => dispatch({ type: 'finance/collection', amount: entry.amount, entry }), []);
  const recordRefund = useCallback((entry) => dispatch({ type: 'finance/refund', amount: entry.amount, entry }), []);
  const updateContact = useCallback((index, changes) => dispatch({ type: 'contact/update', index, changes }), []);
  const addContact = useCallback((contact) => dispatch({ type: 'contact/add', contact }), []);
  const value = useMemo(
    () => ({
      role: findRole(state.role),
      setRole,
      data: demoData,
      appointments: state.appointments,
      visits: state.visits,
      clinicalRecords: state.clinicalRecords,
      followups: state.followups,
      finance: state.finance,
      contacts: state.contacts,
      impactFresh: state.impactFresh,
      bookingOpen: state.bookingOpen,
      openBooking,
      closeBooking,
      addAppointment,
      updateAppointment,
      updateVisit,
      updateClinicalRecord,
      addFollowup,
      updateFollowup,
      setImpactFresh,
      recordCollection,
      recordRefund,
      updateContact,
      addContact,
    }),
    [
      setRole,
      state.role,
      state.appointments,
      state.visits,
      state.clinicalRecords,
      state.followups,
      state.finance,
      state.contacts,
      state.impactFresh,
      state.bookingOpen,
      openBooking,
      closeBooking,
      addAppointment,
      updateAppointment,
      updateVisit,
      updateClinicalRecord,
      addFollowup,
      updateFollowup,
      setImpactFresh,
      recordCollection,
      recordRefund,
      updateContact,
      addContact,
    ],
  );

  return <DemoContext.Provider value={value}>{children}</DemoContext.Provider>;
}

export function useDemo() {
  const context = useContext(DemoContext);
  if (!context) throw new Error('useDemo must be used within DemoProvider.');
  return context;
}
