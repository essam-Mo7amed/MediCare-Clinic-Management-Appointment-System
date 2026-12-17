import { useState } from 'react';
import { DateTime } from 'luxon';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Button, Card } from '@/components/ui/index.js';

function LeaveRow({ item, manager, refresh, notify }) {
  const { request } = useAuth();
  const [preview, setPreview] = useState(null);
  const [historyOpen, setHistoryOpen] = useState(false);
  const [ack, setAck] = useState(false);
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const path = '/leave/' + item.id;
  const history = useResource(historyOpen ? path + '/history' : null, request, item.version);
  const local = (v) => DateTime.fromISO(v).setZone(item.timeZoneId).toFormat('yyyy-MM-dd HH:mm');
  async function act(op) {
    setBusy(true);
    setError('');
    try {
      if (op === 'impact') {
        setAck(false);
        setPreview(await request(path + '/impact'));
        return;
      }
      const saved = await request(path + '/' + op, {
        method: 'POST',
        body: {
          expectedVersion: item.version,
          reason,
          impactRevision: preview?.revision,
          acknowledge: ack,
        },
      });
      notify('Leave request ' + saved.state.toLowerCase() + '.');
      refresh();
    } catch (e) {
      setPreview(null);
      setAck(false);
      setError(e.message);
      if (e.status === 409) {
        notify(e.message);
        refresh();
      }
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <h3>
        {item.doctor} · {item.state}
      </h3>
      <p>
        {local(item.startUtc)} – {local(item.endUtc)} ({item.timeZoneId})
      </p>
      <p>Private reason · {item.reason}</p>
      <Button variant="secondary" onClick={() => setHistoryOpen(!historyOpen)}>
        Decision history
      </Button>
      {historyOpen &&
        (history.data ? (
          <ol>
            {history.data.map((h) => (
              <li key={h.version}>
                {h.state} · {local(h.at)} · {h.reason}
              </li>
            ))}
          </ol>
        ) : (
          <p>{history.error || 'Loading decisions…'}</p>
        ))}
      {(item.state === 'Pending' || (manager && item.state === 'Approved')) && (
        <>
          <label className="d-block mt-2">
            Decision reason{' '}
            <input value={reason} maxLength={500} onChange={(e) => setReason(e.target.value)} />
          </label>
          {manager && item.state === 'Pending' ? (
            <>
              <Button disabled={busy} onClick={() => act('impact')}>
                Review impact
              </Button>
              <Button
                variant="secondary"
                disabled={busy || !reason.trim()}
                onClick={() => act('reject')}
              >
                Reject leave
              </Button>
              {preview && (
                <section>
                  <p>Affected reservations · {preview.count}</p>
                  <ul>
                    {preview.appointments.map((a) => (
                      <li key={a.appointmentId}>
                        {a.patient} · {a.reference || 'Historical reservation'} ·{' '}
                        {a.localStart.replace('T', ' ')} – {a.localEnd.slice(11, 16)} · {a.status} ·{' '}
                        {a.manual ? 'Manual coordination required' : 'Version ' + a.version}
                      </li>
                    ))}
                  </ul>
                  <label>
                    <input
                      type="checkbox"
                      checked={ack}
                      onChange={(e) => setAck(e.target.checked)}
                    />{' '}
                    I acknowledge the impact on these reservations
                  </label>
                  <Button
                    disabled={
                      busy || !ack || !reason.trim() || preview.appointments.some((x) => x.manual)
                    }
                    onClick={() => act('approve')}
                  >
                    Approve leave
                  </Button>
                </section>
              )}
            </>
          ) : (
            <Button
              variant="secondary"
              disabled={busy || !reason.trim()}
              onClick={() => act('withdraw')}
            >
              Withdraw leave
            </Button>
          )}
        </>
      )}
      {error && <p role="alert">{error}</p>}
    </Card>
  );
}
export default function LeaveRequests({ manager = false }) {
  const { request } = useAuth();
  const [revision, setRevision] = useState(0);
  const refresh = () => setRevision((x) => x + 1);
  const list = useResource(manager ? '/leave' : '/leave/mine', request, revision);
  const [notice, notify] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function submit(e) {
    e.preventDefault();
    const form = e.currentTarget;
    const fields = Object.fromEntries(new FormData(form));
    setBusy(true);
    setError('');
    try {
      await request('/leave', { method: 'POST', body: fields });
      form.reset();
      notify('Leave request submitted.');
      refresh();
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <section className="d-grid gap-3">
      <h2>{manager ? 'Leave impact review' : 'My leave requests'}</h2>
      {!manager && (
        <Card>
          <form className="workspace-fields" onSubmit={submit}>
            <label>
              Leave start (clinic time) <input required type="datetime-local" name="localStart" />
            </label>
            <label>
              Leave end (clinic time) <input required type="datetime-local" name="localEnd" />
            </label>
            <label>
              Private leave reason <input required maxLength={500} name="reason" />
            </label>
            <Button variant="primary" type="submit" disabled={busy}>
              Submit leave request
            </Button>
          </form>
        </Card>
      )}
      <Button className="justify-self-start" variant="secondary" onClick={refresh}>
        Refresh requests
      </Button>
      {notice && <p role="status">{notice}</p>}
      {(error || list.error) && <p role="alert">{error || list.error}</p>}
      {list.loading && <p role="status">Loading requests…</p>}
      {list.data?.length === 0 && <p>No leave requests.</p>}
      {list.data?.map((x) => (
        <LeaveRow
          key={x.id + '-' + x.version}
          item={x}
          manager={manager}
          refresh={refresh}
          notify={notify}
        />
      ))}
    </section>
  );
}
