import { describe, expect, it } from 'vitest';
import { canCancelByPatient, canRescheduleByPatient } from './cancellation.js';
import { canReplaceAppointmentByPatient, resolveReschedule } from './reschedule.js';

describe('inclusive patient change cutoff', () => {
  const originalStart = '2026-12-02T10:30:00.000Z';

  it('allows cancellation exactly 24 hours before the original start', () => {
    expect(canCancelByPatient('2026-12-01T10:30:00.000Z', originalStart)).toBe(true);
  });

  it('denies cancellation one minute after the cutoff', () => {
    expect(canCancelByPatient('2026-12-01T10:31:00.000Z', originalStart)).toBe(false);
  });

  it('applies the same original-start cutoff to rescheduling', () => {
    expect(canRescheduleByPatient('2026-12-01T10:30:00.000Z', originalStart)).toBe(true);
    expect(canReplaceAppointmentByPatient('2026-12-01T10:31:00.000Z', originalStart)).toBe(false);
  });
});

describe('reschedule replacement outcome', () => {
  it('keeps the original appointment and saved terms unchanged when a slot is lost', () => {
    const original = Object.freeze({
      ref: 'DEMO-24091',
      start: 'Sun 10:30',
      fee: 500,
      status: 'Confirmed',
    });
    const result = resolveReschedule(original, { start: 'Mon 11:00', fee: 700 }, false);
    expect(result).toEqual({ ok: false, appointment: original });
    expect(result.appointment).toBe(original);
    expect(original).toEqual({
      ref: 'DEMO-24091',
      start: 'Sun 10:30',
      fee: 500,
      status: 'Confirmed',
    });
  });

  it('changes the appointment only after a replacement is available', () => {
    const original = { ref: 'DEMO-24091', start: 'Sun 10:30', fee: 500 };
    const result = resolveReschedule(original, { start: 'Mon 11:00' }, true);
    expect(result.ok).toBe(true);
    expect(result.appointment).toEqual({ ref: 'DEMO-24091', start: 'Mon 11:00', fee: 500 });
    expect(original.start).toBe('Sun 10:30');
  });
});
