import { describe, expect, it } from 'vitest';
import {
  calculateAppointmentEnd,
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
