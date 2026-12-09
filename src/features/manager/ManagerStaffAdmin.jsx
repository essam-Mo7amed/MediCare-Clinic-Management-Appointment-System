import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Button, Card } from '@/components/ui/index.js';
import styles from './ManagerStaffAdmin.module.css';

export default function ManagerStaffAdmin() {
  const { request } = useAuth();
  const [revision, refresh] = useState(0),
    [busy, setBusy] = useState(false),
    [notice, setNotice] = useState(''),
    [error, setError] = useState('');
  const path = '/Manager/doctor-applications';
  const pending = useResource(path + '/pending', request, revision);
  async function decide(e, id) {
    e.preventDefault();
    if (busy) return;
    const approved = e.nativeEvent.submitter?.value === 'approve';
    const reason = new FormData(e.currentTarget).get('reason').trim();
    if (!approved && !reason) {
      setError('Enter a rejection reason.');
      return;
    }
    setBusy(true);
    setNotice('');
    setError('');
    try {
      const response = await request(path + '/' + id + '/decision', {
        method: 'PUT',
        body: { isApproved: approved, rejectionReason: approved ? null : reason },
      });
      setNotice(response.message || 'Decision saved.');
      refresh((n) => n + 1);
    } catch (cause) {
      setError(cause.message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card className={styles.card} title="Doctor applications">
      {pending.loading && <p role="status">Loading applications…</p>}
      {notice && <p role="status">{notice}</p>}
      {(error || pending.error) && (
        <p role="alert">
          {error || pending.error}{' '}
          <Button
            onClick={() => {
              setError('');
              refresh((n) => n + 1);
            }}
          >
            Refresh applications
          </Button>
        </p>
      )}
      {pending.data?.length === 0 && <p>No pending applications.</p>}
      {pending.data?.map((d) => (
        <form className={styles.row} key={d.doctorId} onSubmit={(e) => decide(e, d.doctorId)}>
          <div>
            <h3>{d.displayName}</h3>
            <p>
              {d.specialization} · {d.email}
            </p>
            <label>
              Rejection reason <input name="reason" />
            </label>
          </div>
          <div>
            <button className="btn btn-primary" value="approve" disabled={busy}>
              Approve
            </button>{' '}
            <button className="btn btn-outline-secondary" value="reject" disabled={busy}>
              Reject
            </button>
          </div>
        </form>
      ))}
    </Card>
  );
}
