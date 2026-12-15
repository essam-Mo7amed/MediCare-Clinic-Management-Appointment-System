import { useLanguage } from '@/app/language.js';
import ClinicalWorkspace from '@/features/doctor/ClinicalWorkspace.jsx';
import { StatusBadge } from '@/components/ui/index.js';
import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';

const MODE_META = {
  waiting: {
    title: 'Waiting queue',
    subtitle: 'Patients checked in and waiting for consultation start.',
  },
  consultations: {
    title: 'Consultations',
    subtitle:
      'Review daily visits, start checked-in consultations, and complete active encounters.',
  },
  clinical: {
    title: 'Notes & prescriptions',
    subtitle:
      'Filtered to started and completed encounters ready for clinical notes, prescriptions, and attachments.',
  },
};

export function ClinicDay({ role, waiting = false, mode = waiting ? 'waiting' : 'desk' }) {
  const { ar, t } = useLanguage();
  const { request } = useAuth();
  const [encounter, openEncounter] = useState(null);
  const [date, setDate] = useState('');
  const [queueOnly, setQueueOnly] = useState(false);
  const [includeAllVisits, setIncludeAllVisits] = useState(mode !== 'clinical');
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
  const button = (visit, action, label, primary = false) => (
    <button
      className={primary ? 'btn btn-primary btn-sm' : 'btn btn-outline-secondary btn-sm'}
      disabled={busy}
      onClick={() => act(visit, action)}
      type="button"
    >
      {t(label)}
    </button>
  );

  const meta = MODE_META[mode] || {
    title: 'Clinic appointments',
    subtitle: 'Operational visit schedule and attendance transitions.',
  };

  const rawItems = data?.items || [];
  const filteredItems = includeAllVisits
    ? rawItems
    : rawItems.filter((visit) => ['InProgress', 'Completed'].includes(visit.status));

  return (
    <section className="d-grid gap-3">
      <div>
        <h2 className="mb-1">{t(meta.title)}</h2>
        <p className="text-muted mb-0">{t(meta.subtitle)}</p>
      </div>

      <div className="card p-3 d-flex flex-wrap gap-3 align-items-end flex-row">
        <label className="d-grid gap-1">
          <span className="small fw-semibold">{t('Clinic date')}</span>
          <input
            className="form-control"
            type="date"
            value={date || data?.day || ''}
            onChange={(event) => setDate(event.target.value)}
          />
        </label>
        {role === 'doctor' && mode === 'consultations' && (
          <label className="d-inline-flex align-items-center gap-2 pb-2">
            <input
              type="checkbox"
              checked={queueOnly}
              onChange={(event) => setQueueOnly(event.target.checked)}
            />
            <span>{t('Waiting only')}</span>
          </label>
        )}
        {role === 'doctor' && mode === 'clinical' && (
          <label className="d-inline-flex align-items-center gap-2 pb-2">
            <input
              type="checkbox"
              checked={includeAllVisits}
              onChange={(event) => setIncludeAllVisits(event.target.checked)}
            />
            <span>{t('Show queued/confirmed visits too')}</span>
          </label>
        )}
        <button
          className="btn btn-outline-secondary"
          onClick={() => reload((current) => current + 1)}
          type="button"
        >
          {t('Refresh')}
        </button>
      </div>

      {message && (
        <p role="status" className="alert alert-info mb-0">
          {message}
        </p>
      )}
      {visits.error && (
        <p role="alert" className="alert alert-danger mb-0">
          {visits.error}
        </p>
      )}
      {visits.loading && <p role="status">{t('Loading appointments…')}</p>}
      {data && (
        <p className="text-muted small mb-0">
          {ar ? (
            'عدد المواعيد ' + filteredItems.length + ' من ' + rawItems.length
          ) : (
            <>
              Showing {filteredItems.length} of {rawItems.length} appointments
            </>
          )}{' '}
          · {data.timeZoneId}
        </p>
      )}
      {!visits.loading && data && filteredItems.length === 0 && (
        <p className="card p-3 mb-0">
          {mode === 'clinical'
            ? 'No started or completed consultations match this date yet. Check "Show queued/confirmed visits too" or pick another clinic date.'
            : 'No appointments recorded for this date.'}
        </p>
      )}

      {filteredItems.map((visit) => (
        <article className="card p-3" key={visit.reference}>
          <div className="d-flex flex-wrap justify-content-between align-items-start gap-2">
            <div>
              <h3 className="h5 mb-1">
                {visit.patient} · {format(visit.scheduled)}
              </h3>
              <p className="text-muted small mb-1">
                {visit.doctor} · Ref: {visit.reference}
              </p>
            </div>
            <StatusBadge status={visit.status} />
          </div>

          {visit.arrival && (
            <p className="small mb-1">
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
          <div className="d-flex flex-wrap gap-3 small text-muted mb-2">
            {visit.started && <span>Started {format(visit.started)}</span>}
            {visit.finished && <span>Completed {format(visit.finished)}</span>}
          </div>

          <div className="d-flex flex-wrap gap-2 align-items-center">
            {role === 'doctor' && ['InProgress', 'Completed'].includes(visit.status) && (
              <button
                className="btn btn-primary btn-sm"
                onClick={() =>
                  openEncounter(encounter === visit.reference ? null : visit.reference)
                }
                type="button"
              >
                {encounter === visit.reference ? 'Close record' : 'Open clinical record'}
              </button>
            )}
            {role === 'doctor' &&
              visit.status === 'CheckedIn' &&
              button(visit, 'start', 'Start consultation', true)}
            {role === 'doctor' &&
              visit.status === 'InProgress' &&
              button(visit, 'complete', 'Complete consultation')}
          </div>

          {encounter === visit.reference && role === 'doctor' && (
            <div className="mt-3 pt-3 border-top">
              <ClinicalWorkspace key={visit.reference + visit.status} reference={visit.reference} />
            </div>
          )}

          {role === 'receptionist' && visit.status === 'Confirmed' && (
            <div className="d-flex flex-wrap gap-2 mt-2">
              {button(visit, 'check-in', 'Check in', true)}
              {Date.parse(visit.end) <= Date.parse(data.now) &&
                button(visit, 'no-show', 'Record no-show')}
            </div>
          )}
          {role === 'receptionist' && visit.status === 'CheckedIn' && (
            <div className="d-flex flex-wrap gap-2 align-items-end mt-2">
              <label className="d-grid gap-1">
                <span className="small">Attendance reason</span>
                <input
                  className="form-control"
                  value={reasons[visit.reference] || ''}
                  maxLength={500}
                  onChange={(event) =>
                    setReasons({ ...reasons, [visit.reference]: event.target.value })
                  }
                />
              </label>
              {button(visit, 'arrived-not-seen', 'Record arrived but not seen')}
            </div>
          )}
        </article>
      ))}
    </section>
  );
}
