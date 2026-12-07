import {
  BOOKING_MAXIMUM_WINDOW_MILLISECONDS,
  BOOKING_MINIMUM_NOTICE_MILLISECONDS,
  SLOT_GRID_MINUTES,
} from './constants.js';

/**
 * Check whether a slot start falls inside the inclusive rolling booking window.
 * @param {Date|string|number} now Current instant.
 * @param {Date|string|number} start Proposed appointment start.
 * @returns {boolean} Whether the start is at least two hours and at most thirty days away.
 */
export function isWithinBookingWindow(now, start) {
  const nowTime = toTimestamp(now);
  const startTime = toTimestamp(start);
  if (nowTime === null || startTime === null) return false;

  const notice = startTime - nowTime;
  return (
    notice >= BOOKING_MINIMUM_NOTICE_MILLISECONDS && notice <= BOOKING_MAXIMUM_WINDOW_MILLISECONDS
  );
}

/**
 * Check whether a start time aligns to the configured five-minute grid.
 * @param {Date|string|number} start Proposed appointment start.
 * @param {number} gridMinutes Grid size in minutes.
 * @returns {boolean} Whether the time has no seconds and is on the grid.
 */
export function isOnSlotGrid(start, gridMinutes = SLOT_GRID_MINUTES) {
  const date = toDate(start);
  if (!date || !Number.isInteger(gridMinutes) || gridMinutes < 1) return false;
  return (
    date.getMinutes() % gridMinutes === 0 && date.getSeconds() === 0 && date.getMilliseconds() === 0
  );
}

/**
 * Validate the booking window and grid alignment for a proposed slot.
 * @param {{now: Date|string|number, start: Date|string|number, durationMinutes: number}} booking Candidate booking.
 * @returns {boolean} Whether the candidate meets these time-boundary rules.
 */
export function isBookingSlotEligible({ now, start, durationMinutes }) {
  return (
    Number.isFinite(durationMinutes) &&
    durationMinutes > 0 &&
    isWithinBookingWindow(now, start) &&
    isOnSlotGrid(start)
  );
}

/**
 * Calculate an appointment end instant without changing the original Date.
 * @param {Date|string|number} start Appointment start.
 * @param {number} durationMinutes Appointment duration.
 * @returns {Date|null} Calculated end or null for invalid input.
 */
export function calculateAppointmentEnd(start, durationMinutes) {
  const startTime = toTimestamp(start);
  if (startTime === null || !Number.isFinite(durationMinutes) || durationMinutes <= 0) return null;
  return new Date(startTime + durationMinutes * 60_000);
}

/**
 * Check two half-open appointment intervals, allowing exact touching endpoints.
 * @param {{start: Date|string|number, end: Date|string|number}} first First interval.
 * @param {{start: Date|string|number, end: Date|string|number}} second Second interval.
 * @returns {boolean} Whether the intervals overlap.
 */
export function intervalsOverlap(first, second) {
  const firstStart = toTimestamp(first.start);
  const firstEnd = toTimestamp(first.end);
  const secondStart = toTimestamp(second.start);
  const secondEnd = toTimestamp(second.end);
  if ([firstStart, firstEnd, secondStart, secondEnd].some((value) => value === null)) return false;
  if (firstStart >= firstEnd || secondStart >= secondEnd) return false;
  return firstStart < secondEnd && secondStart < firstEnd;
}

/**
 * Find active doctor or patient overlap, excluding the appointment being replaced.
 * @param {{ref?: string, patient: string, doctor: string, start: Date|string|number, end: Date|string|number}} proposed Proposed appointment.
 * @param {Array<{ref?: string, patient: string, doctor: string, start: Date|string|number, end: Date|string|number, status: string}>} appointments Existing appointment list.
 * @returns {boolean} Whether an active appointment conflicts by doctor or patient.
 */
export function hasScheduleConflict(proposed, appointments) {
  return appointments.some((appointment) => {
    if (appointment.ref && appointment.ref === proposed.ref) return false;
    if (!['Confirmed', 'Checked in'].includes(appointment.status)) return false;
    if (!intervalsOverlap(proposed, appointment)) return false;
    return appointment.doctor === proposed.doctor || appointment.patient === proposed.patient;
  });
}

/**
 * Check overlap for the weekly weekday/time labels used by the local demo.
 * @param {{patient: string, doctor: string, start: string, end: string}} proposed Proposed demo appointment.
 * @param {Array<{patient: string, doctor: string, start: string, end: string, status: string}>} appointments Existing demo appointments.
 * @returns {boolean} Whether an active appointment overlaps for the same doctor or patient.
 */
export function hasDemoScheduleConflict(proposed, appointments) {
  const proposedInterval = parseDemoInterval(proposed.start, proposed.end);
  if (!proposedInterval) return false;
  const week = 7 * 24 * 60;

  return appointments.some((appointment) => {
    if (!['Confirmed', 'Checked in'].includes(appointment.status)) return false;
    if (appointment.doctor !== proposed.doctor && appointment.patient !== proposed.patient) return false;
    const interval = parseDemoInterval(appointment.start, appointment.end);
    if (!interval) return false;
    return [-week, 0, week].some((offset) =>
      proposedInterval.start < interval.end + offset && interval.start + offset < proposedInterval.end,
    );
  });
}

/**
 * Resolve the illustrative boundary selector to a stable instant for UI rule demonstrations.
 * @param {string} boundary Selected boundary scenario.
 * @returns {string} ISO timestamp used by the local demo.
 */
export function getDemoBoundaryStart(boundary) {
  const starts = {
    standard: '2026-12-01T12:30:00.000Z',
    early: '2026-12-01T11:00:00.000Z',
    minimum: '2026-12-01T12:30:00.000Z',
    horizon: '2026-12-31T10:30:00.000Z',
    beyond: '2026-12-31T10:35:00.000Z',
  };
  return starts[boundary] ?? starts.standard;
}

/**
 * Calculate the display end time for a weekday/time slot.
 * @param {string} slot Demo slot such as "Sun 10:30".
 * @param {number} durationMinutes Appointment duration.
 * @returns {string} 24-hour time string.
 */
export function getDemoEndTime(slot, durationMinutes) {
  if (typeof slot !== 'string' || !Number.isFinite(durationMinutes) || durationMinutes <= 0) {
    return '—';
  }
  const time = slot.split(' ').at(-1);
  if (!/^\d{1,2}:\d{2}$/.test(time)) return '—';
  const [hours, minutes] = time.split(':').map(Number);
  if (hours > 23 || minutes > 59) return '—';
  const endMinutes = hours * 60 + minutes + durationMinutes;
  return `${String(Math.floor(endMinutes / 60) % 24).padStart(2, '0')}:${String(endMinutes % 60).padStart(2, '0')}`;
}

function parseDemoInterval(start, end) {
  const startMinutes = parseDemoTime(start);
  const endMinutes = parseDemoTime(end, start);
  if (startMinutes === null || endMinutes === null) return null;
  const adjustedEnd = endMinutes <= startMinutes ? endMinutes + 24 * 60 : endMinutes;
  return { start: startMinutes, end: adjustedEnd };
}

function parseDemoTime(value, reference = '') {
  if (typeof value !== 'string') return null;
  const match = /^(?:(Sun|Mon|Tue|Wed|Thu|Fri|Sat)\s+)?(\d{1,2}):(\d{2})$/.exec(value.trim());
  if (!match) return null;
  const day = match[1] ?? /^(Sun|Mon|Tue|Wed|Thu|Fri|Sat)\s+/.exec(reference)?.[1];
  const hour = Number(match[2]);
  const minute = Number(match[3]);
  const dayIndex = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'].indexOf(day);
  if (dayIndex < 0 || hour > 23 || minute > 59) return null;
  return dayIndex * 24 * 60 + hour * 60 + minute;
}

function toDate(value) {
  if (value === null || value === undefined || value === '') return null;
  const date = value instanceof Date ? new Date(value.getTime()) : new Date(value);
  return Number.isNaN(date.getTime()) ? null : date;
}

function toTimestamp(value) {
  const date = toDate(value);
  return date ? date.getTime() : null;
}
