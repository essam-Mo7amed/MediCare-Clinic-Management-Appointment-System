const base = (import.meta.env.VITE_API_BASE_URL || '/api').replace(/\/$/, '');
const messages = {
  400: 'Check the submitted details.',
  401: 'Sign in again to continue.',
  403: 'Your account cannot access this resource.',
  404: 'The requested record was not found.',
  409: 'The record has changed.',
  429: 'Too many attempts. Try again later.',
};

export const apiRoutes = {
  assistant: {
    ask: '/assistant/ask',
  },
  doctors: {
    list: '/Doctors',
    detail: (id) => `/Doctors/${id}`,
    update: (id) => `/Doctors/${id}`,
    deactivate: (id) => `/Doctors/${id}/deactivate`,
  },
  specializations: {
    list: '/Specializations',
    detail: (id) => `/Specializations/${id}`,
    create: '/Specializations',
    update: (id) => `/Specializations/${id}`,
    deactivate: (id) => `/Specializations/${id}/deactivate`,
  },
  workingHours: {
    list: (doctorId) => `/WorkingHours/doctor/${doctorId}`,
    create: (doctorId) => `/WorkingHours/doctor/${doctorId}`,
    update: (id) => `/WorkingHours/${id}`,
    delete: (id) => `/WorkingHours/${id}`,
  },
  vacations: {
    list: (doctorId) => `/DoctorVacations/doctor/${doctorId}`,
    create: (doctorId) => `/DoctorVacations/doctor/${doctorId}`,
    update: (id) => `/DoctorVacations/${id}`,
    delete: (id) => `/DoctorVacations/${id}`,
  },
  appointments: {
    receipt: (reference) => `/bookings/${reference}`,
    record: (appointmentId) => `/clinical/appointments/${appointmentId}/record`,
    patientRecord: (appointmentId) => `/clinical/patients/me/records/${appointmentId}`,
  },
};

export function errorMessage(status, payload) {
  if (status >= 500) return 'The clinic service is unavailable. Try again later.';
  const fields = payload?.errors;
  const details =
    fields &&
    Object.values(fields)
      .flat()
      .filter((x) => typeof x === 'string')
      .join(' ');
  return (
    details ||
    payload?.message ||
    (typeof payload === 'string' && payload) ||
    messages[status] ||
    'The request failed.'
  );
}

export async function api(path, { method = 'GET', body, token, onUnauthorized, signal, download = false } = {}) {
  let response;
  try {
    response = await fetch(base + path, {
      method,
      signal,
      credentials: 'omit',
      headers: {
        Accept: 'application/json',
        ...(body && !(body instanceof FormData) && { 'Content-Type': 'application/json' }),
        ...(token && { Authorization: 'Bearer ' + token }),
      },
      body: body instanceof FormData ? body : body ? JSON.stringify(body) : undefined,
    });
  } catch (error) {
    if (error.name === 'AbortError') throw error;
    throw new Error('Cannot reach the clinic. Check your connection and try again.');
  }
  if (token && response.status === 401) onUnauthorized?.(token);
  if (response.ok && download) return response.blob();
  const raw = await response.text();
  const contentType = response.headers.get('content-type') || '';
  let data = contentType.includes('html') ? null : raw;
  if (raw && contentType.includes('json')) {
    try {
      data = JSON.parse(raw);
    } catch {
      if (response.ok) throw new Error('The clinic returned an unreadable response.');
      data = null;
    }
  }
  if (!response.ok) {
    throw Object.assign(new Error(errorMessage(response.status, data)), {
      status: response.status,
    });
  }
  if (raw && !contentType.includes('json') && !contentType.startsWith('text/plain')) {
    throw new Error('The clinic API returned an unexpected response. Check the API address.');
  }
  return data;
}
