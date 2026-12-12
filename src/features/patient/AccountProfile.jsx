import { Link } from 'react-router-dom';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useNotifications } from '@/app/NotificationProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Card, MetricTile } from '@/components/ui/index.js';

export default function AccountProfile({ compact = false }) {
  const { session, request, logout } = useAuth();
  const notifications = useNotifications();
  const isPatient = session?.roles?.some((r) => r.toLowerCase() === 'patient');

  const upcoming = useResource(isPatient ? '/appointments/mine?view=upcoming' : null, request);
  const finance = useResource(isPatient ? '/finance/mine' : null, request);
  const records = useResource(
    isPatient && !compact ? '/clinical/patients/me/records' : null,
    request,
  );

  const upcomingCount = upcoming.data?.items?.length ?? 0;
  const outstanding = finance.data ? `${finance.data.totalOutstanding.toFixed(2)} ${finance.data.currency}` : '—';
  const unreadCount = notifications?.unreadCount ?? 0;

  if (compact) {
    return (
      <Card className="mb-3" title={`Welcome, ${session.name}`}>
        <div className="d-flex flex-wrap gap-3 align-items-center justify-content-between">
          <div className="d-flex flex-wrap gap-3">
            <MetricTile
              detail="Scheduled upcoming visits"
              label="Upcoming"
              value={upcoming.loading ? '…' : String(upcomingCount)}
            />
            <MetricTile
              detail="Remaining completed visit fees"
              label="Balance due"
              value={finance.loading ? '…' : outstanding}
            />
            <MetricTile
              detail="Unread clinic updates"
              label="Notifications"
              value={String(unreadCount)}
            />
          </div>
          <div className="d-flex flex-wrap gap-2">
            <Link className="btn btn-outline-primary btn-sm" to="/workspace/patient/appointments">
              Appointments
            </Link>
            <Link className="btn btn-outline-secondary btn-sm" to="/workspace/patient/records">
              My records
            </Link>
            <Link className="btn btn-outline-secondary btn-sm" to="/workspace/patient/billing">
              Billing
            </Link>
            <Link className="btn btn-outline-secondary btn-sm" to="/workspace/patient/inbox">
              Inbox
            </Link>
          </div>
        </div>
      </Card>
    );
  }

  return (
    <section className="d-grid gap-3">
      <Card title="Account & identity">
        <p className="mb-1">
          <strong>Name:</strong> {session.name}
        </p>
        <p className="mb-2">
          <strong>Authorized roles:</strong> {session.roles.join(', ')}
        </p>
        <p className="text-muted small mb-3">
          Security policy: Bearer session tokens remain strictly in browser memory (never saved to
          persistent storage) and require fresh sign-in after a page reload. Disabling an account
          or rotating its security stamp immediately revokes API and SignalR access.
        </p>
        <div className="d-flex flex-wrap gap-2">
          <Link className="btn btn-outline-primary btn-sm" to="/access">
            Password recovery & access
          </Link>
          <button className="btn btn-outline-danger btn-sm" type="button" onClick={logout}>
            Sign out now
          </button>
        </div>
      </Card>

      {isPatient && (
        <Card title="Patient account summary">
          <div className="d-flex flex-wrap gap-3 mb-3">
            <MetricTile
              detail="Confirmed upcoming visits"
              label="Upcoming appointments"
              value={upcoming.loading ? '…' : String(upcomingCount)}
            />
            <MetricTile
              detail="Released clinical records"
              label="Medical records"
              value={records.loading ? '…' : String(records.data?.length ?? 0)}
            />
            <MetricTile
              detail="Remaining balance due"
              label="Outstanding balance"
              value={finance.loading ? '…' : outstanding}
            />
            <MetricTile
              detail="Unread persistent inbox items"
              label="Unread notifications"
              value={String(unreadCount)}
            />
          </div>
          <div className="d-flex flex-wrap gap-2">
            <Link className="btn btn-outline-primary btn-sm" to="/workspace/patient/directory">
              Find a doctor
            </Link>
            <Link className="btn btn-outline-secondary btn-sm" to="/workspace/patient/appointments">
              Appointments
            </Link>
            <Link className="btn btn-outline-secondary btn-sm" to="/workspace/patient/records">
              My records
            </Link>
            <Link className="btn btn-outline-secondary btn-sm" to="/workspace/patient/billing">
              Billing
            </Link>
            <Link className="btn btn-outline-secondary btn-sm" to="/workspace/patient/inbox">
              Notifications inbox
            </Link>
          </div>
        </Card>
      )}
    </section>
  );
}
