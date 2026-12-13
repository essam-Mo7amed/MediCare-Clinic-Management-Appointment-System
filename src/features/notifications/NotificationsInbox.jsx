import { useState } from 'react';
import { Bell, MailCheck } from 'lucide-react';
import { useNotifications } from '@/app/NotificationProvider.jsx';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import styles from '../patient/PatientInbox.module.css';

export default function NotificationsInbox() {
  const { unreadCount, items, loading, error, connected, reload, markRead, markAllRead } =
    useNotifications();
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState('');

  async function onMarkRead(id) {
    setBusy(true);
    setActionError('');
    try {
      await markRead(id);
    } catch (err) {
      setActionError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function onMarkAllRead() {
    setBusy(true);
    setActionError('');
    try {
      await markAllRead();
    } catch (err) {
      setActionError(err.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Notifications inbox</p>
        <h2>Clinic updates and reminders</h2>
        <span>
          Unread: {unreadCount} · Real-time SignalR: {connected ? 'Connected' : 'Polling/Reconnecting'}
        </span>
      </section>

      <div className="d-flex flex-wrap gap-2">
        <Button disabled={busy || unreadCount === 0} onClick={onMarkAllRead} variant="primary">
          Mark all as read
        </Button>
        <Button disabled={busy || loading} onClick={reload} variant="secondary">
          Refresh notifications
        </Button>
      </div>

      {loading && <p role="status">Loading notifications…</p>}
      {(error || actionError) && <p role="alert">{error || actionError}</p>}
      {!loading && items.length === 0 && <p>No notifications in your inbox yet.</p>}

      <div className={styles.list}>
        {items.map((item) => (
          <Card
            className={`${styles.item} ${item.isRead ? styles.read : ''}`}
            key={item.id}
          >
            <span className={styles.icon}>
              {item.isRead ? (
                <MailCheck aria-hidden="true" size={21} />
              ) : (
                <Bell aria-hidden="true" size={21} />
              )}
            </span>
            <div className={styles.copy}>
              <div className={styles.titleRow}>
                <h3>{item.title}</h3>
                <StatusBadge status={item.isRead ? 'Completed' : 'Confirmed'} />
              </div>
              <p>{item.message}</p>
              <small>
                {item.type} · {new Date(item.createdUtc).toLocaleString()} · Email:{' '}
                {item.emailStatus} · SMS: {item.smsStatus}
              </small>
            </div>
            {!item.isRead && (
              <Button disabled={busy} onClick={() => onMarkRead(item.id)} variant="quiet">
                Mark read
              </Button>
            )}
          </Card>
        ))}
      </div>

      <p className={styles.note}>
        In-app notifications are persisted in SQL Server. External email/SMS failures do not reverse
        committed bookings.
      </p>
    </div>
  );
}
