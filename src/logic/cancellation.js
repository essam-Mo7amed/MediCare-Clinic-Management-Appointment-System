import { CANCELLATION_CUTOFF_MILLISECONDS } from './constants.js';

/**
 * Check patient self-service cancellation against the original appointment start.
 * @param {Date|string|number} now Current instant.
 * @param {Date|string|number} originalStart Original scheduled start.
 * @returns {boolean} Whether cancellation is at least 24 hours before the original start.
 */
export function canCancelByPatient(now, originalStart) {
  const nowTime = toTimestamp(now);
  const startTime = toTimestamp(originalStart);
  return (
    nowTime !== null &&
    startTime !== null &&
    startTime - nowTime >= CANCELLATION_CUTOFF_MILLISECONDS
  );
}

/**
 * Check patient self-service rescheduling against the original appointment start.
 * @param {Date|string|number} now Current instant.
 * @param {Date|string|number} originalStart Original scheduled start.
 * @returns {boolean} Whether rescheduling remains before the inclusive 24-hour cutoff.
 */
export function canRescheduleByPatient(now, originalStart) {
  return canCancelByPatient(now, originalStart);
}

function toTimestamp(value) {
  if (value === null || value === undefined || value === '') return null;
  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? null : date.getTime();
}
