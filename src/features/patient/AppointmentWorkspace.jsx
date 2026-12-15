import { lazy, Suspense, useCallback, useState } from 'react';
import { DateTime } from 'luxon';
import { useAuth } from '@/app/AuthProvider.jsx';
import { Card, Button, Skeleton } from '@/components/ui/index.js';
import { useResource } from '@/hooks/useResource.js';
import { calendarRange } from '@/logic/appointment-management.js';
import { apiRoutes } from '@/logic/api.js';
import AppointmentChangeDialog from './AppointmentChangeDialog.jsx';

const DoctorCalendar = lazy(() => import('../doctor/DoctorCalendar.jsx'));

function RelatedBookings({ reference, revision }) {
  const { request } = useAuth();
  const related = useResource('/contact-tasks/related/' + reference, request, revision);
  return related.error ? (
    <p role="alert">{related.error}</p>
  ) : (
    related.data?.map((ref) => <p key={ref}>Linked appointment {ref}</p>)
  );
}

function History({ reference, revision }) {
  const { request } = useAuth();
  const history = useResource('/appointments/' + reference + '/history', request, revision);
  if (history.error) return <p role="alert">{history.error}</p>;
  if (!history.data) return <p role="status">Loading changes…</p>;
  if (!history.data.length) return <p>No changes recorded.</p>;
  return (
    <ol>
      {history.data.map((h) => (
        <li key={h.after.version}>
          Version {h.after.version} ·{' '}
          {h.operation === 'ClinicCancelled'
            ? 'Cancelled by clinic'
            : h.operation === 'PatientCancelled'
              ? 'Cancelled'
              : h.operation === 'PatientRescheduled'
                ? 'Rescheduled'
                : h.after.status}{' '}
          · {DateTime.fromISO(h.at).setZone(h.after.policy.timeZoneId).toFormat('yyyy-MM-dd HH:mm')}
          {h.reason && ' · ' + h.reason}
        </li>
      ))}
    </ol>
  );
}

function BookingReceipt({ reference, revision }) {
  const { request } = useAuth();
  const receipt = useResource(apiRoutes.appointments.receipt(reference), request, revision);
  if (receipt.loading) return <Skeleton lines={3} />;
  if (receipt.error) return <p role="alert">{receipt.error}</p>;
  if (!receipt.data) return null;
  const saved = receipt.data;
  return (
    <div className="border-top pt-2">
      <strong>Original booking receipt</strong>
      <p className="mb-1">
        {saved.type} · {saved.durationMinutes} minutes · {saved.fee.toFixed(2)} {saved.currency}
      </p>
      <p className="mb-0">
        Bookings open {saved.policy.noticeHours} hours ahead for up to {saved.policy.horizonDays} days;
        cancellation cutoff is {saved.policy.cancellationHours} hours ({saved.policy.timeZoneId}).
      </p>
    </div>
  );
}

export default function AppointmentWorkspace({ role }) {
  const { request } = useAuth();
  const patient = role === 'patient',
    doctor = role === 'doctor';
  const [view, setView] = useState(patient ? 'upcoming' : 'all');
  const [status, setStatus] = useState('');
  const [page, setPage] = useState(1);
  const [zone, setZone] = useState('Africa/Cairo');
  const [date, setDate] = useState(() => DateTime.now().setZone(zone).toISODate());
  const [period, setPeriod] = useState('day');
  const [expanded, setExpanded] = useState(null);
  const [dialog, setDialog] = useState(null);
  const [notice, setNotice] = useState('');
  const [revision, setRevision] = useState(0);
  const params = new URLSearchParams({ view, page: String(page) });
  if (status) params.set('status', status);
  if (doctor) {
    const range = calendarRange(date, period, zone);
    params.set('from', range.from);
    params.set('until', range.until);
  }
  const endpoint = patient ? 'mine' : doctor ? 'assigned' : 'operations';
  const load = useCallback(
    async (path, opts) => {
      const first = await request(path, opts);
      if (doctor && first.timeZoneId !== zone && !opts.signal.aborted) setZone(first.timeZoneId);
      if (!doctor || !first.hasMore) return first;
      const items = [...first.items];
      const url = new URL(path, 'http://localhost');
      let next = 2;
      let more = first.hasMore;
      while (more) {
        url.searchParams.set('page', String(next++));
        const data = await request(url.pathname + url.search, opts);
        items.push(...data.items);
        more = data.hasMore;
      }
      return { ...first, items, hasMore: false };
    },
    [request, doctor, zone],
  );
  const result = useResource('/appointments/' + endpoint + '?' + params, load, revision);
  const refresh = () => setRevision((r) => r + 1);
  const items = result.data?.items;
  return (
    <section className="d-grid gap-3">
      <h2>
        {doctor ? 'Assigned appointments' : patient ? 'My appointments' : 'Appointment overview'}
      </h2>
      <div className="d-flex flex-wrap align-items-center gap-3">
        {doctor ? (
          <>
            <label>
              Calendar date{' '}
              <input
                type="date"
                value={date}
                onChange={(e) => {
                  if (e.target.value) setDate(e.target.value);
                }}
              />
            </label>
            <label>
              Calendar view{' '}
              <select value={period} onChange={(e) => setPeriod(e.target.value)}>
                <option value="day">Day</option>
                <option value="week">Week</option>
              </select>
            </label>
          </>
        ) : (
          <label>
            Show{' '}
            <select
              value={view}
              onChange={(e) => {
                setView(e.target.value);
                setPage(1);
              }}
            >
              <option value="upcoming">Upcoming</option>
              <option value="history">History and cancelled</option>
              <option value="all">All appointments</option>
            </select>
          </label>
        )}
        {!patient && (
          <label>
            Status{' '}
            <select
              value={status}
              onChange={(e) => {
                setStatus(e.target.value);
                setPage(1);
              }}
            >
              <option value="">All statuses</option>
              {[
                'Pending',
                'Confirmed',
                'CheckedIn',
                'InProgress',
                'Completed',
                'Cancelled',
                'NoShow',
                'ArrivedNotSeen',
              ].map((s) => (
                <option key={s}>{s}</option>
              ))}
            </select>
          </label>
        )}
        <Button variant="secondary" onClick={refresh}>
          Refresh
        </Button>
      </div>
      {notice && <p role="status">{notice}</p>}
      {result.loading && <p role="status">Loading appointments…</p>}
      {result.error && <p role="alert">{result.error}</p>}
      {doctor && items && (
        <Suspense fallback={<p role="status">Loading calendar…</p>}>
          <DoctorCalendar
            key={date + period + zone}
            date={date}
            period={period}
            zone={zone}
            items={items}
          />
        </Suspense>
      )}
      {result.data && <small>Clinic time ({result.data.timeZoneId})</small>}
      {items?.length === 0 && <p>No appointments in this view.</p>}
      {items?.map((x) => (
        <Card key={x.id}>
          <h3>
            {patient ? x.doctor : x.patient} · {x.status}
          </h3>
          <p>
            {x.localStart.replace('T', ' ').slice(0, 16)} – {x.localEnd.slice(11, 16)} ·{' '}
            {x.type || 'Type unavailable'}
          </p>
          <Button variant="secondary" onClick={() => setExpanded(expanded === x.id ? null : x.id)}>
            {expanded === x.id ? 'Hide details' : 'View details'}
          </Button>
          {expanded === x.id && (
            <>
              <p>
                {x.doctor} · {x.specialization}
              </p>
              {x.reference ? (
                <>
                  <p>
                    Booking reference {x.reference} · Version {x.version}
                  </p>
                  <p>
                    {x.durationMinutes} minutes · {x.fee.toFixed(2)} {x.currency} · Change cutoff{' '}
                    {x.cutoffHours} hours
                  </p>
                </>
              ) : (
                <p>Historical appointment · Saved booking terms unavailable.</p>
              )}
              {patient && x.reference && (
                <>
                  <BookingReceipt reference={x.reference} revision={revision} />
                  <History reference={x.reference} revision={revision} />
                  <RelatedBookings reference={x.reference} revision={revision} />
                </>
              )}
              {x.canChange && (
                <div className="d-flex gap-2">
                  <Button onClick={() => setDialog({ item: x, mode: 'reschedule' })}>
                    Reschedule
                  </Button>
                  <Button variant="danger" onClick={() => setDialog({ item: x, mode: 'cancel' })}>
                    Cancel appointment
                  </Button>
                </div>
              )}
            </>
          )}
        </Card>
      ))}
      {!doctor && (page > 1 || result.data?.hasMore) && (
        <div>
          <Button disabled={page === 1} onClick={() => setPage(page - 1)}>
            Previous page
          </Button>
          <Button disabled={!result.data?.hasMore} onClick={() => setPage(page + 1)}>
            Next page
          </Button>
        </div>
      )}
      {dialog && (
        <AppointmentChangeDialog
          {...dialog}
          close={() => setDialog(null)}
          refresh={refresh}
          committed={(receipt) => {
            setDialog(null);
            setNotice(receipt.reference + ' · ' + receipt.status + ' · Version ' + receipt.version);
            refresh();
          }}
        />
      )}
    </section>
  );
}
