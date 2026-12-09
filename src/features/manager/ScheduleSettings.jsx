import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Card, Button } from '@/components/ui/index.js';

const days = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
function IntervalFields() {
  return (
    <>
      <label>
        Weekday{' '}
        <select name="day">
          {days.map((d, i) => (
            <option key={d} value={i}>
              {d}
            </option>
          ))}
        </select>
      </label>
      <label>
        Start <input type="time" name="start" required />
      </label>
      <label>
        End <input type="time" name="end" required />
      </label>
    </>
  );
}
export default function ScheduleSettings({ own = false }) {
  const { request } = useAuth();
  const doctors = useResource(own ? null : '/Doctors');
  const [selected, setSelected] = useState('');
  const id = selected || doctors.data?.[0]?.doctorId;
  return (
    <section>
      {!own && (
        <label>
          Doctor{' '}
          <select value={id || ''} onChange={(e) => setSelected(e.target.value)}>
            {doctors.data?.map((d) => (
              <option key={d.doctorId} value={d.doctorId}>
                {d.displayName}
              </option>
            ))}
          </select>
        </label>
      )}
      {doctors.loading && <p role="status">Loading doctors…</p>}
      {doctors.error && <p role="alert">{doctors.error}</p>}
      {!own && doctors.data?.length === 0 && <p>No approved doctors are available.</p>}
      {(id || own) && <ScheduleEditor key={id || 'mine'} id={id} request={request} own={own} />}
    </section>
  );
}
function ScheduleEditor({ id, request, own }) {
  const [revision, refresh] = useState(0),
    [busy, setBusy] = useState(false),
    [error, setError] = useState(''),
    [message, setMessage] = useState('');
  const base = '/scheduling/doctor/' + id;
  const state = useResource(own ? '/scheduling/mine' : base, request, revision);
  const leave = useResource(
    state.data ? '/DoctorVacations/doctor/' + state.data.doctorId : null,
    request,
    revision,
  );
  async function save(path, method, body) {
    if (busy) return;
    setBusy(true);
    setError('');
    setMessage('');
    try {
      await request(path, { method, body });
      setMessage('Schedule saved.');
      refresh((n) => n + 1);
    } catch (cause) {
      setError(cause.message);
    } finally {
      setBusy(false);
    }
  }
  function submit(event, kind) {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(event.currentTarget));
    if (kind === 'terms')
      return save(base + '/offerings/' + data.type, 'PUT', {
        durationMinutes: Number(data.duration),
        fee: Number(data.fee),
        active: data.active === 'on',
      });
    if (kind === 'leave')
      return save('/DoctorVacations/doctor/' + id, 'POST', {
        startDate: data.first,
        endDate: data.last,
      });
    return save(kind === 'break' ? base + '/breaks' : '/WorkingHours/doctor/' + id, 'POST', {
      dayOfWeek: Number(data.day),
      startTime: data.start + ':00',
      endTime: data.end + ':00',
    });
  }
  const schedule = state.data;
  return (
    <div className="d-grid gap-3 mt-3">
      {(error || state.error || leave.error) && (
        <p role="alert">{error || state.error || leave.error}</p>
      )}
      {message && <p role="status">{message}</p>}
      {state.loading && <p role="status">Loading schedule…</p>}
      {schedule && (
        <>
          <Card title="Appointment offerings">
            {schedule.offerings.length === 0 && <p>No configured offerings.</p>}
            {schedule.offerings.map((t) => (
              <p key={t.typeId}>
                {t.name} · {t.durationMinutes} minutes · {t.fee.toFixed(2)} {t.currency} ·{' '}
                {t.active ? 'Published' : 'Inactive'}
              </p>
            ))}
            {!own && (
              <form
                className="d-flex flex-wrap gap-3 align-items-end"
                onSubmit={(e) => submit(e, 'terms')}
              >
                <label>
                  Appointment type{' '}
                  <select name="type">
                    <option value="1">Consultation</option>
                    <option value="2">Follow-up</option>
                  </select>
                </label>
                <label>
                  Duration (minutes){' '}
                  <input name="duration" type="number" min="5" max="240" required />
                </label>
                <label>
                  Fee <input name="fee" type="number" min="0" step="0.01" required />
                </label>
                <label>
                  <input type="checkbox" name="active" defaultChecked /> Published
                </label>
                <Button type="submit" disabled={busy}>
                  Save offering
                </Button>
              </form>
            )}
          </Card>
          {['hours', 'break'].map((kind) => (
            <Card title={kind === 'hours' ? 'Working intervals' : 'Breaks'} key={kind}>
              {(kind === 'hours' ? schedule.hours : schedule.breaks).length === 0 && (
                <p>No intervals configured.</p>
              )}
              {(kind === 'hours' ? schedule.hours : schedule.breaks).map((x) => (
                <p key={x.id}>
                  {days[x.dayOfWeek]} {x.startTime.slice(0, 5)} – {x.endTime.slice(0, 5)}{' '}
                  {!own && (
                    <Button
                      disabled={busy}
                      onClick={() =>
                        save(
                          kind === 'hours' ? '/WorkingHours/' + x.id : base + '/breaks/' + x.id,
                          'DELETE',
                        )
                      }
                    >
                      Remove
                    </Button>
                  )}
                </p>
              ))}
              {!own && (
                <form
                  className="d-flex flex-wrap gap-3 align-items-end"
                  onSubmit={(e) => submit(e, kind)}
                >
                  <IntervalFields />
                  <Button type="submit" disabled={busy}>
                    {kind === 'hours' ? 'Add working interval' : 'Add break'}
                  </Button>
                </form>
              )}
            </Card>
          ))}
          <Card title="Vacation dates">
            {leave.loading && <p>Loading dates…</p>}
            {leave.data?.length === 0 && <p>No vacation dates configured.</p>}
            {leave.data?.map((x) => (
              <p key={x.doctorVacationId}>
                {x.startDate.slice(0, 10)} – {x.endDate.slice(0, 10)}{' '}
                {!own && (
                  <Button
                    disabled={busy}
                    onClick={() => save('/DoctorVacations/' + x.doctorVacationId, 'DELETE')}
                  >
                    Remove
                  </Button>
                )}
              </p>
            ))}
            {!own && (
              <form
                className="d-flex flex-wrap gap-3 align-items-end"
                onSubmit={(e) => submit(e, 'leave')}
              >
                <label>
                  First date <input type="date" name="first" required />
                </label>
                <label>
                  Last date <input type="date" name="last" required />
                </label>
                <Button type="submit" disabled={busy}>
                  Add vacation
                </Button>
              </form>
            )}
          </Card>
        </>
      )}
    </div>
  );
}
