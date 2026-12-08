import { useCallback, useReducer } from 'react';

const initialState = {
  step: 0,
  values: {
    doctor: '',
    type: 'Consultation',
    slot: '',
    patient: '',
    termsAccepted: false,
    boundary: 'standard',
  },
  message: '',
  blocked: false,
  result: null,
};

function bookingReducer(state, action) {
  if (action.type === 'field/change') {
    return {
      ...state,
      values: { ...state.values, [action.field]: action.value },
      message: '',
      blocked: false,
      result: null,
    };
  }
  if (action.type === 'step/set') return { ...state, step: action.step, message: '' };
  if (action.type === 'terms/changed') {
    return {
      ...state,
      values: { ...state.values, termsAccepted: false },
      message: action.message,
      blocked: true,
    };
  }
  if (action.type === 'conflict')
    return { ...state, message: action.message, blocked: true, result: null };
  if (action.type === 'success')
    return { ...state, result: action.result, message: '', blocked: false };
  if (action.type === 'reset') return initialState;
  return state;
}

export function useBookingFlow() {
  const [state, dispatch] = useReducer(bookingReducer, initialState);
  const updateField = useCallback(
    (field, value) => dispatch({ type: 'field/change', field, value }),
    [],
  );
  const setStep = useCallback((step) => dispatch({ type: 'step/set', step }), []);
  const showConflict = useCallback((message) => dispatch({ type: 'conflict', message }), []);
  const showChangedTerms = useCallback(
    (message) => dispatch({ type: 'terms/changed', message }),
    [],
  );
  const confirm = useCallback((result) => dispatch({ type: 'success', result }), []);
  const reset = useCallback(() => dispatch({ type: 'reset' }), []);

  return { ...state, updateField, setStep, showConflict, showChangedTerms, confirm, reset };
}
