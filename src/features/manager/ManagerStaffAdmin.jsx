import { useLanguage } from '@/app/language.js';
import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Button, Card } from '@/components/ui/index.js';
import styles from './ManagerStaffAdmin.module.css';

export default function ManagerStaffAdmin() {
  const { t } = useLanguage();
  const { request } = useAuth();
  const [revision, refresh] = useState(0);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const [roleFilter, setRoleFilter] = useState('');
  const [activeFilter, setActiveFilter] = useState('');
  const [searchInput, setSearchInput] = useState('');
  const [query, setQuery] = useState('');

  const path = '/Manager/doctor-applications';
  const pending = useResource(path + '/pending', request, revision);

  const userParams = new URLSearchParams();
  if (roleFilter) userParams.set('role', roleFilter);
  if (activeFilter) userParams.set('active', activeFilter);
  if (query) userParams.set('q', query);
  const users = useResource('/Manager/users?' + userParams.toString(), request, revision);

  async function createReceptionist(e) {
    e.preventDefault();
    if (busy) return;
    const form = e.currentTarget;
    const data = Object.fromEntries(new FormData(form));
    setBusy(true);
    setNotice('');
    setError('');
    try {
      const response = await request('/Manager/create-receptionist', {
        method: 'POST',
        body: {
          fullName: data.fullName.trim(),
          email: data.email.trim(),
          phoneNumber: data.phoneNumber?.trim() || null,
          password: data.password,
        },
      });
      form.reset();
      setNotice(response.message || 'Receptionist account created.');
      refresh((n) => n + 1);
    } catch (cause) {
      setError(cause.message);
    } finally {
      setBusy(false);
    }
  }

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

  async function toggleStatus(user) {
    if (busy) return;
    setBusy(true);
    setNotice('');
    setError('');
    try {
      const response = await request('/Manager/users/' + user.userId + '/status', {
        method: 'PUT',
        body: { isActive: !user.isActive },
      });
      setNotice(response.message || 'Account updated.');
      refresh((n) => n + 1);
    } catch (cause) {
      setError(cause.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="d-grid gap-3">
      {notice && <p role="status">{notice}</p>}
      {(error || pending.error || users.error) && (
        <p role="alert">{error || pending.error || users.error}</p>
      )}

      <Card className={styles.card} title={t('Create receptionist account')}>
        <form className="workspace-fields workspace-fields-pairs" onSubmit={createReceptionist}>
          <label>
            {t('Full name')} <input name="fullName" required />
          </label>
          <label>
            {t('Email')} <input name="email" type="email" required />
          </label>
          <label>
            {t('Phone number')} <input name="phoneNumber" type="tel" />
          </label>
          <label>
            {t('Password')} <input name="password" type="password" minLength={8} required />
          </label>
          <div>
            <Button type="submit" variant="primary" disabled={busy}>
              {t('Create receptionist')}
            </Button>
          </div>
        </form>
      </Card>

      <Card className={styles.card} title={t('Doctor applications')}>
        {pending.loading && <p role="status">Loading applications…</p>}
        {pending.data?.length === 0 && <p>{t('No pending applications.')}</p>}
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

      <Card className={styles.card} title={t('User and staff accounts')}>
        <div className="workspace-fields mb-3">
          <label>
            {t('Role')}{' '}
            <select value={roleFilter} onChange={(e) => setRoleFilter(e.target.value)}>
              <option value="">{t('All roles')}</option>
              <option value="Patient">{t('Patient')}</option>
              <option value="Doctor">{t('Doctor')}</option>
              <option value="Receptionist">{t('Receptionist')}</option>
              <option value="Manager">{t('Manager')}</option>
            </select>
          </label>
          <label>
            {t('Account status')}{' '}
            <select value={activeFilter} onChange={(e) => setActiveFilter(e.target.value)}>
              <option value="">{t('All statuses')}</option>
              <option value="true">{t('Active')}</option>
              <option value="false">{t('Inactive')}</option>
            </select>
          </label>
          <label>
            {t('Search name or email')}{' '}
            <input value={searchInput} onChange={(e) => setSearchInput(e.target.value)} />
          </label>
          <Button type="button" onClick={() => setQuery(searchInput.trim())}>
            {t('Search users')}
          </Button>
          <Button variant="secondary" type="button" onClick={() => refresh((n) => n + 1)}>
            {t('Refresh')}
          </Button>
        </div>
        {users.loading && <p role="status">{t('Loading accounts…')}</p>}
        {users.data?.length === 0 && <p>{t('No matching user accounts.')}</p>}
        {users.data?.length > 0 && (
          <div style={{ overflowX: 'auto' }}>
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t('Name')}</th>
                  <th scope="col">{t('Email')}</th>
                  <th scope="col">{t('Roles')}</th>
                  <th scope="col">{t('Status')}</th>
                  <th scope="col">{t('Action')}</th>
                </tr>
              </thead>
              <tbody>
                {users.data.map((u) => (
                  <tr key={u.userId}>
                    <td>{u.fullName}</td>
                    <td>{u.email}</td>
                    <td>
                      {u.roles.map(t).join(', ') || 'Pending'}
                      {u.doctorApprovalStatus ? ` (${u.doctorApprovalStatus})` : ''}
                    </td>
                    <td>{t(u.isActive ? 'Active' : 'Inactive')}</td>
                    <td>
                      <Button
                        variant={u.isActive ? 'danger' : 'secondary'}
                        disabled={busy}
                        onClick={() => toggleStatus(u)}
                      >
                        {t(u.isActive ? 'Deactivate' : 'Activate')}
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </div>
  );
}
