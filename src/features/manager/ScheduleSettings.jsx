import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { useToast } from '@/hooks/useToast.js';
import { Card, Button, EmptyState, FormField, Skeleton } from '@/components/ui/index.js';
import { Form } from 'react-bootstrap';
import styles from './ScheduleSettings.module.css';
import { apiRoutes } from '@/logic/api.js';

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
      {doctors.loading && <Skeleton lines={2} title />}
      {doctors.error && <p role="alert">{doctors.error}</p>}
      {!own && doctors.data?.length === 0 && (
        <EmptyState description="Approved doctors will appear when available." title="No approved doctors" />
      )}
      {(id || own) && <ScheduleEditor key={id || 'mine'} id={id} request={request} own={own} />}
    </section>
  );
}
function ScheduleEditor({ id, request, own }) {
  const [revision, refresh] = useState(0),
    [busy, setBusy] = useState(false),
    [error, setError] = useState(''),
    [message, setMessage] = useState(''),
    [editing, setEditing] = useState(null);
  const { showToast } = useToast();
  const base = '/scheduling/doctor/' + id;
  const state = useResource(own ? '/scheduling/mine' : base, request, revision);
  const workingHours = useResource(
    state.data ? apiRoutes.workingHours.list(state.data.doctorId) : null,
    request,
    revision,
  );
  const leave = useResource(state.data ? apiRoutes.vacations.list(state.data.doctorId) : null, request, revision);
  async function save(path, method, body) {
    if (busy) return;
    setBusy(true);
    setError('');
    setMessage('');
    try {
      await request(path, { method, body });
      setMessage('Schedule saved.');
      showToast('Schedule changes saved.', 'success');
      refresh((n) => n + 1);
    } catch (cause) {
      setError(cause.message);
      showToast(cause.message, 'error');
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
    if (kind === 'edit-hours')
      return save(apiRoutes.workingHours.update(data.id), 'PUT', {
        dayOfWeek: Number(data.day),
        startTime: data.start + ':00',
        endTime: data.end + ':00',
      });
    if (kind === 'edit-vacation')
      return save(apiRoutes.vacations.update(data.id), 'PUT', {
        startDate: data.first,
        endDate: data.last,
        reason: data.reason.trim() || null,
      });
    if (kind === 'leave')
      return save(apiRoutes.vacations.create(id), 'POST', {
        startDate: data.first,
        endDate: data.last,
        reason: data.reason.trim() || null,
      });
    return save(kind === 'break' ? base + '/breaks' : '/WorkingHours/doctor/' + id, 'POST', {
      dayOfWeek: Number(data.day),
      startTime: data.start + ':00',
      endTime: data.end + ':00',
    });
  }
  const schedule = state.data;
  const hours =
    workingHours.data?.map((item) => ({
      id: item.workingHourId,
      dayOfWeek: item.dayOfWeek,
      startTime: item.startTime,
      endTime: item.endTime,
    })) ?? schedule?.hours ?? [];
  return (
    <div className="d-grid gap-3 mt-3">
      {(error || state.error || workingHours.error || leave.error) && (
        <p role="alert">{error || state.error || workingHours.error || leave.error}</p>
      )}
      {message && <p role="status">{message}</p>}
      {state.loading && <Skeleton lines={5} title />}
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
              {(kind === 'hours' ? hours : schedule.breaks).length === 0 && (
                <EmptyState description="Add an interval to publish this part of the schedule." title="No intervals configured" />
              )}
              {(kind === 'hours' ? hours : schedule.breaks).map((x) => (
                <p key={x.id}>
                  {days[x.dayOfWeek]} {x.startTime.slice(0, 5)} – {x.endTime.slice(0, 5)}{' '}
                  {!own && (
                    <span className={styles.rowActions}>
                      {kind === 'hours' && (
                        <Button
                          disabled={busy}
                          onClick={() =>
                            setEditing({
                              kind: 'hours',
                              id: x.id,
                              day: x.dayOfWeek,
                              start: x.startTime.slice(0, 5),
                              end: x.endTime.slice(0, 5),
                            })
                          }
                        >
                          Edit
                        </Button>
                      )}
                      <Button
                        disabled={busy}
                        onClick={() =>
                          save(
                            kind === 'hours' ? apiRoutes.workingHours.delete(x.id) : base + '/breaks/' + x.id,
                            'DELETE',
                          )
                        }
                        variant="danger"
                      >
                        Remove
                      </Button>
                    </span>
                  )}
                </p>
              ))}
              {editing?.kind === 'hours' && kind === 'hours' && (
                <form className={styles.editForm} onSubmit={(event) => submit(event, 'edit-hours')}>
                  <input name="id" type="hidden" value={editing.id} />
                  <FormField id="edit-working-day" label="Weekday" required>
                    <Form.Select defaultValue={editing.day} name="day">
                      {days.map((day, index) => (
                        <option key={day} value={index}>
                          {day}
                        </option>
                      ))}
                    </Form.Select>
                  </FormField>
                  <FormField id="edit-working-start" label="Start" required>
                    <Form.Control defaultValue={editing.start} name="start" required type="time" />
                  </FormField>
                  <FormField id="edit-working-end" label="End" required>
                    <Form.Control defaultValue={editing.end} name="end" required type="time" />
                  </FormField>
                  <Button disabled={busy} type="submit" variant="primary">
                    Save interval
                  </Button>
                  <Button disabled={busy} onClick={() => setEditing(null)}>
                    Cancel
                  </Button>
                </form>
              )}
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
            {leave.loading && <Skeleton lines={2} />}
            {leave.data?.length === 0 && (
              <EmptyState description="Add a whole-date block when a doctor is unavailable." title="No vacation dates" />
            )}
            {leave.data?.map((x) => (
              <p key={x.doctorVacationId}>
                {x.startDate.slice(0, 10)} – {x.endDate.slice(0, 10)}{' '}
                {!own && (
                  <span className={styles.rowActions}>
                    <Button
                      disabled={busy}
                      onClick={() =>
                        setEditing({
                          kind: 'vacation',
                          id: x.doctorVacationId,
                          first: x.startDate.slice(0, 10),
                          last: x.endDate.slice(0, 10),
                        })
                      }
                    >
                      Edit
                    </Button>
                    <Button
                      disabled={busy}
                      onClick={() => save('/DoctorVacations/' + x.doctorVacationId, 'DELETE')}
                      variant="danger"
                    >
                      Remove
                    </Button>
                  </span>
                )}
              </p>
            ))}
            {editing?.kind === 'vacation' && (
              <form className={styles.editForm} onSubmit={(event) => submit(event, 'edit-vacation')}>
                <input name="id" type="hidden" value={editing.id} />
                <p className={styles.privateReasonNote}>
                  The read endpoint omits the private reason. Enter its replacement, or leave this blank to clear it.
                </p>
                <FormField id="edit-vacation-start" label="First date" required>
                  <Form.Control defaultValue={editing.first} name="first" required type="date" />
                </FormField>
                <FormField id="edit-vacation-end" label="Last date" required>
                  <Form.Control defaultValue={editing.last} name="last" required type="date" />
                </FormField>
                <FormField id="edit-vacation-reason" label="Replacement private reason">
                  <Form.Control maxLength={500} name="reason" />
                </FormField>
                <Button disabled={busy} type="submit" variant="primary">
                  Save dates
                </Button>
                <Button disabled={busy} onClick={() => setEditing(null)}>
                  Cancel
                </Button>
              </form>
            )}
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
                <label>
                  Private reason (optional) <input maxLength={500} name="reason" />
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
