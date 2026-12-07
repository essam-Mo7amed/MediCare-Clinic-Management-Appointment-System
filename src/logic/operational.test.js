import { describe, expect, it } from 'vitest';
import {
  canApproveImpactReview,
  canCheckIn,
  canFinishConsultation,
  canRecordNoShow,
  canStartConsultation,
} from './operational.js';

describe('clinic-local check-in boundary', () => {
  it('allows a confirmed appointment only on its clinic-local date', () => {
    expect(
      canCheckIn({
        status: 'Confirmed',
        appointmentLocalDate: '2026-12-01',
        clinicLocalDate: '2026-12-01',
      }),
    ).toBe(true);
    expect(
      canCheckIn({
        status: 'Confirmed',
        appointmentLocalDate: '2026-12-02',
        clinicLocalDate: '2026-12-01',
      }),
    ).toBe(false);
  });

  it('denies early check-in for a cancelled appointment', () => {
    expect(
      canCheckIn({
        status: 'Cancelled',
        appointmentLocalDate: '2026-12-01',
        clinicLocalDate: '2026-12-01',
      }),
    ).toBe(false);
  });
});

describe('schedule impact freshness', () => {
  it('blocks approval until the affected set has been refreshed', () => {
    expect(canApproveImpactReview(false)).toBe(false);
    expect(canApproveImpactReview(true)).toBe(true);
  });
});

describe('separate Visit lifecycle', () => {
  it('starts only from Checked in and enforces one in-progress consultation', () => {
    expect(canStartConsultation({ status: 'Checked in', anyVisitInProgress: false })).toBe(true);
    expect(canStartConsultation({ status: 'Checked in', anyVisitInProgress: true })).toBe(false);
    expect(canStartConsultation({ status: 'Confirmed', anyVisitInProgress: false })).toBe(false);
  });

  it('finishes only an In consultation visit', () => {
    expect(canFinishConsultation('In consultation')).toBe(true);
    expect(canFinishConsultation('Checked in')).toBe(false);
    expect(canFinishConsultation('Finished')).toBe(false);
  });
});

describe('manual no-show outcome', () => {
  const scheduledEnd = '2026-12-01T11:00:00.000Z';

  it('allows a verified no-show only after scheduled end', () => {
    expect(
      canRecordNoShow({
        now: '2026-12-01T11:00:00.000Z',
        scheduledEnd,
        arrivalRecorded: false,
        visitStarted: false,
        clinicCancelled: false,
      }),
    ).toBe(true);
    expect(
      canRecordNoShow({
        now: '2026-12-01T10:59:59.000Z',
        scheduledEnd,
        arrivalRecorded: false,
        visitStarted: false,
        clinicCancelled: false,
      }),
    ).toBe(false);
  });

  it('denies no-show when arrival, a visit, or clinic cancellation is present', () => {
    const base = {
      now: '2026-12-01T11:01:00.000Z',
      scheduledEnd,
      arrivalRecorded: false,
      visitStarted: false,
      clinicCancelled: false,
    };
    expect(canRecordNoShow({ ...base, arrivalRecorded: true })).toBe(false);
    expect(canRecordNoShow({ ...base, visitStarted: true })).toBe(false);
    expect(canRecordNoShow({ ...base, clinicCancelled: true })).toBe(false);
  });
});
