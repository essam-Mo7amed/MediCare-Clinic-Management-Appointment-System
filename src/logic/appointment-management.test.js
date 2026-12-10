import { describe, it, expect } from 'vitest';
import { calendarRange, calendarEvents, changeBody } from './appointment-management.js';

describe('appointment management', () => {
  it('requests one clinic-local day or Monday through Sunday in UTC', () => {
    expect(calendarRange('2026-12-09', 'day', 'Africa/Cairo')).toEqual({
      from: '2026-12-08T22:00:00.000Z',
      until: '2026-12-09T22:00:00.000Z',
    });
    expect(calendarRange('2026-12-09', 'week', 'Africa/Cairo').until).toBe(
      '2026-12-13T22:00:00.000Z',
    );
  });
  it('retains UTC instants and leaves unresolved appointments to the list', () => {
    const x = {
      id: 2,
      patient: 'Patient',
      status: 'Confirmed',
      startUtc: '2026-12-09T08:00:00Z',
      endUtc: '2026-12-09T08:30:00Z',
    };
    const events = calendarEvents([{ id: 1 }, x]);
    expect(events).toHaveLength(1);
    expect(events[0]).toMatchObject({ id: '2', start: x.startUtc, end: x.endUtc });
  });
  it('includes consented terms only for a replacement', () => {
    const cancellation = changeBody(2, '  requested  ');
    expect(cancellation.reason).toBe('requested');
    expect(cancellation).not.toHaveProperty('consent');
    const move = changeBody(2, '', 'utc', 'version');
    expect(move).toMatchObject({
      reason: null,
      expectedVersion: 2,
      startUtc: 'utc',
      termsVersion: 'version',
      consent: true,
    });
    expect(move.idempotencyKey).not.toBe(cancellation.idempotencyKey);
  });
});
