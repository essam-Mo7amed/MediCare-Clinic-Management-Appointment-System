/**
 * Check same-clinic-day check-in eligibility for a confirmed appointment.
 * @param {{status: string, appointmentLocalDate: string, clinicLocalDate: string}} checkIn Candidate appointment and clinic-local dates.
 * @returns {boolean} Whether check-in is allowed on this clinic-local date.
 */
export function canCheckIn({ status, appointmentLocalDate, clinicLocalDate }) {
  return (
    status === 'Confirmed' &&
    Boolean(appointmentLocalDate) &&
    appointmentLocalDate === clinicLocalDate
  );
}

/**
 * Require a refreshed affected set before approving schedule impact.
 * @param {boolean} impactIsFresh Whether the review reflects the current affected set.
 * @returns {boolean} Whether approval can proceed.
 */
export function canApproveImpactReview(impactIsFresh) {
  return impactIsFresh === true;
}

/**
 * Check whether a verified no-show outcome can be recorded after scheduled end.
 * @param {{now: Date|string|number, scheduledEnd: Date|string|number, arrivalRecorded: boolean, visitStarted: boolean, clinicCancelled: boolean}} attendance Visit and appointment evidence.
 * @returns {boolean} Whether no-show is an allowed manual outcome.
 */
export function canRecordNoShow({
  now,
  scheduledEnd,
  arrivalRecorded,
  visitStarted,
  clinicCancelled,
}) {
  const nowTime = toTimestamp(now);
  const endTime = toTimestamp(scheduledEnd);
  return (
    nowTime !== null &&
    endTime !== null &&
    nowTime >= endTime &&
    !arrivalRecorded &&
    !visitStarted &&
    !clinicCancelled
  );
}

function toTimestamp(value) {
  if (value === null || value === undefined || value === '') return null;
  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? null : date.getTime();
}
