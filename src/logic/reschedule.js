import { canRescheduleByPatient } from './cancellation.js';

/**
 * Return a reschedule result while preserving the original object on failure.
 * @param {object} original Existing appointment and saved terms.
 * @param {object} replacement Proposed replacement appointment fields.
 * @param {boolean} replacementAvailable Whether the selected slot is still available.
 * @returns {{ok: boolean, appointment: object}} Result with the unchanged original on failure.
 */
export function resolveReschedule(original, replacement, replacementAvailable) {
  if (!replacementAvailable) return { ok: false, appointment: original };
  return { ok: true, appointment: { ...original, ...replacement } };
}

/**
 * Check reschedule permission using the original appointment start.
 * @param {Date|string|number} now Current instant.
 * @param {Date|string|number} originalStart Original scheduled start.
 * @returns {boolean} Whether self-service rescheduling is still allowed.
 */
export function canReplaceAppointmentByPatient(now, originalStart) {
  return canRescheduleByPatient(now, originalStart);
}
