import { describe, expect, it } from 'vitest';
import {
  calculateAppointmentEnd,
  getDemoBoundaryStart,
  getDemoEndTime,
  hasDemoScheduleConflict,
  hasScheduleConflict,
  intervalsOverlap,
  isBookingSlotEligible,
  isOnSlotGrid,
  isWithinBookingWindow,
} from './booking.js';

const now = '2026-12-01T10:30:00.000Z';

describe('booking-window rules', () => {
  it('rejects a slot only 30 minutes away and allows the exact two-hour minimum', () => {
    expect(isWithinBookingWindow(now, '2026-12-01T11:00:00.000Z')).toBe(false);
    expect(isWithinBookingWindow(now, '2026-12-01T12:30:00.000Z')).toBe(true);
  });

  it('allows exactly 30 days and rejects 30 days plus five minutes', () => {
    expect(isWithinBookingWindow(now, '2026-12-31T10:30:00.000Z')).toBe(true);
    expect(isWithinBookingWindow(now, '2026-12-31T10:35:00.000Z')).toBe(false);
  });

  it('requires a valid five-minute start grid and positive duration', () => {
    expect(isOnSlotGrid('2026-12-01T10:35:00.000Z')).toBe(true);
    expect(isOnSlotGrid('2026-12-01T10:32:00.000Z')).toBe(false);
    expect(
      isBookingSlotEligible({ now, start: '2026-12-01T12:30:00.000Z', durationMinutes: 30 }),
    ).toBe(true);
    expect(
      isBookingSlotEligible({ now, start: '2026-12-01T12:30:00.000Z', durationMinutes: 0 }),
    ).toBe(false);
  });

  it('rejects invalid timestamp inputs', () => {
    expect(isWithinBookingWindow(null, '2026-12-01T12:30:00.000Z')).toBe(false);
    expect(isOnSlotGrid('not-a-time')).toBe(false);
  });

  it('calculates the scheduled end without mutating its start', () => {
    const start = new Date('2026-12-01T12:30:00.000Z');
    const end = calculateAppointmentEnd(start, 30);
    expect(end.toISOString()).toBe('2026-12-01T13:00:00.000Z');
    expect(start.toISOString()).toBe('2026-12-01T12:30:00.000Z');
  });
});

describe('half-open overlap rules', () => {
  it('allows appointments that touch at the endpoint', () => {
    expect(
      intervalsOverlap(
        { start: '2026-12-01T10:30:00Z', end: '2026-12-01T11:00:00Z' },
        { start: '2026-12-01T11:00:00Z', end: '2026-12-01T11:30:00Z' },
      ),
    ).toBe(false);
  });

  it('blocks overlapping doctor or patient appointments', () => {
    const proposed = {
      ref: 'new',
      doctor: 'Dr. Yasmine Karim',
      patient: 'Mariam Hassan',
      start: '2026-12-01T10:45:00Z',
      end: '2026-12-01T11:15:00Z',
    };
    const existing = {
      ref: 'existing',
      doctor: 'Dr. Yasmine Karim',
      patient: 'Omar Ali',
      start: '2026-12-01T10:30:00Z',
      end: '2026-12-01T11:00:00Z',
      status: 'Confirmed',
    };
    expect(hasScheduleConflict(proposed, [existing])).toBe(true);
    expect(
      hasScheduleConflict(proposed, [
        { ...existing, doctor: 'Dr. Ahmed Ali', patient: 'Mariam Hassan' },
      ]),
    ).toBe(true);
    expect(hasScheduleConflict(proposed, [{ ...existing, status: 'Cancelled' }])).toBe(false);
  });
});

describe('demo schedule conflicts', () => {
  const appointments = [
    { patient: 'Mariam Hassan', doctor: 'Dr. Yasmine Karim', start: 'Sun 10:30', end: '11:00', status: 'Confirmed' },
    { patient: 'Omar Ali', doctor: 'Dr. Ahmed Ali', start: 'Sun 11:15', end: '11:45', status: 'Confirmed' },
  ];

  it('rejects doctor or patient overlaps while allowing touching intervals', () => {
    expect(hasDemoScheduleConflict({ patient: 'Other', doctor: 'Dr. Yasmine Karim', start: 'Sun 10:45', end: '11:15' }, appointments)).toBe(true);
    expect(hasDemoScheduleConflict({ patient: 'Mariam Hassan', doctor: 'Other', start: 'Sun 10:30', end: '11:00' }, appointments)).toBe(true);
    expect(hasDemoScheduleConflict({ patient: 'Other', doctor: 'Dr. Yasmine Karim', start: 'Sun 11:00', end: '11:30' }, appointments)).toBe(false);
  });
});

describe('demo booking display helpers', () => {
  it('keeps stable boundary examples and calculates a display end time', () => {
    const starts = { standard: '2026-12-01T12:30:00.000Z', early: '2026-12-01T11:00:00.000Z' };
    expect(getDemoBoundaryStart('early', starts)).toBe('2026-12-01T11:00:00.000Z');
    expect(getDemoBoundaryStart('unknown', starts)).toBe('2026-12-01T12:30:00.000Z');
    expect(getDemoEndTime('Sun 23:45', 30)).toBe('00:15');
    expect(getDemoEndTime('', 30)).toBe('—');
  });
});
