import { DateTime } from 'luxon';

export function calendarRange(date, view, zone) {
  const day = DateTime.fromISO(date, { zone });
  const first = view === 'week' ? day.startOf('week') : day.startOf('day');
  const end = first.plus(view === 'week' ? { weeks: 1 } : { days: 1 });
  return { from: first.toUTC().toISO(), until: end.toUTC().toISO() };
}

export function calendarEvents(items) {
  return items
    .filter((x) => x.startUtc && x.endUtc)
    .map((x) => ({
      id: String(x.id),
      title: x.patient + ' · ' + x.status,
      start: x.startUtc,
      end: x.endUtc,
      backgroundColor: x.status === 'Cancelled' ? '#555' : undefined,
    }));
}

export function changeBody(version, reason, slot, termsVersion) {
  return {
    expectedVersion: version,
    reason: reason.trim() || null,
    idempotencyKey: crypto.randomUUID(),
    ...(slot && { startUtc: slot, termsVersion, consent: true }),
  };
}
