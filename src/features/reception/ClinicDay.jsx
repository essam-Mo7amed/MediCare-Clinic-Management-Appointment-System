import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';

export function ClinicDay({ role, waiting = false }) {
  const { request } = useAuth();
  const [date, setDate] = useState('');
  const [queueOnly, setQueueOnly] = useState(false);
  const [revision, reload] = useState(0);
  const [message, notify] = useState('');
  const [busy, setBusy] = useState(false);
  const [reasons, setReasons] = useState({});
  const visits = useResource(
    '/desk/visits?waiting=' + (waiting || queueOnly) + (date ? '&date=' + date : ''),
    request,
    revision,
  );

  async function act(visit, action) {
    setBusy(true);
    try {
      const result = await request('/desk/visits/' + visit.reference + '/' + action, {
        method: 'POST',
        body: {
          expectedVersion: visit.version,
          reason: action === 'arrived-not-seen' ? reasons[visit.reference] : null,
        },
      });
      notify('Recorded ' + result.status + ' for ' + visit.patient + '.');
    } catch (error) {
      notify(error.message);
    } finally {
      setBusy(false);
      reload((current) => current + 1);
    }
  }

  const data = visits.data;
  const format = (time) =>
    time &&
    new Date(time).toLocaleTimeString([], {
      timeZone: data.timeZoneId,
      hour: '2-digit',
      minute: '2-digit',
    });
  const button = (visit, action, label) => (
    <button disabled={busy} onClick={() => act(visit, action)}>
      {label}
    </button>
  );

  return (
    <section>
      <h2>{waiting ? 'Waiting queue' : 'Clinic appointments'}</h2>
      <label>
        Clinic date{' '}
        <input
          type="date"
          value={date || data?.day || ''}
          onChange={(event) => setDate(event.target.value)}
        />
      </label>{' '}
      {role === 'doctor' && (
        <label>
          <input
            type="checkbox"
            checked={queueOnly}
            onChange={(event) => setQueueOnly(event.target.checked)}
          />{' '}
          Waiting only
        </label>
      )}
      <button onClick={() => reload((current) => current + 1)}>Refresh</button>
      {message && <p role="status">{message}</p>}
      {visits.error && <p role="alert">{visits.error}</p>}
      {visits.loading && <p role="status">Loading appointments…</p>}
      {data && (
        <p>
          {data.items.length} appointments · {data.timeZoneId}
        </p>
      )}
      {data?.items.map((visit) => (
        <article className="card p-3 my-2" key={visit.reference}>
          <h3>
            {visit.patient} · {format(visit.scheduled)}
          </h3>
          <p>
            {visit.doctor} · {visit.status} · {visit.reference}
          </p>
          {visit.arrival && (
            <p>
              Arrived {format(visit.arrival)}
              {visit.status === 'CheckedIn' &&
                ' · Waiting ' +
                  Math.max(
                    0,
                    Math.floor((Date.parse(data.now) - Date.parse(visit.arrival)) / 60000),
                  ) +
                  ' minutes'}
            </p>
          )}
          {visit.started && <p>Started {format(visit.started)}</p>}
          {visit.finished && <p>Completed {format(visit.finished)}</p>}
          {role === 'receptionist' && visit.status === 'Confirmed' && (
            <div>
              {button(visit, 'check-in', 'Check in')}{' '}
              {Date.parse(visit.end) <= Date.parse(data.now) &&
                button(visit, 'no-show', 'Record no-show')}
            </div>
          )}
          {role === 'receptionist' && visit.status === 'CheckedIn' && (
            <div>
              <label>
                Attendance reason{' '}
                <input
                  value={reasons[visit.reference] || ''}
                  maxLength={500}
                  onChange={(event) =>
                    setReasons({ ...reasons, [visit.reference]: event.target.value })
                  }
                />
              </label>{' '}
              {button(visit, 'arrived-not-seen', 'Record arrived but not seen')}
            </div>
          )}
          {role === 'doctor' &&
            visit.status === 'CheckedIn' &&
            button(visit, 'start', 'Start consultation')}
          {role === 'doctor' &&
            visit.status === 'InProgress' &&
            button(visit, 'complete', 'Complete consultation')}
        </article>
      ))}
    </section>
  );
}
