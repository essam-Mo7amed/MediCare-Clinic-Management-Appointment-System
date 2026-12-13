import { ArrowRight, CalendarCheck2, HeartPulse, Inbox } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { useNotifications } from '@/app/NotificationProvider.jsx';
import { Button, Card, MetricTile, StatusBadge } from '@/components/ui/index.js';
import styles from './PatientHome.module.css';

export default function PatientHome() {
  const navigate = useNavigate();
  const { request } = useAuth();
  const notifications = useNotifications();
  const appointments = useResource('/appointments/mine?view=upcoming&page=1', request);
  const records = useResource('/clinical/patients/me/records', request);
  const nextAppointment = appointments.data?.items[0];
  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Patient overview</p>
        <h2>Care, with a clearer next step.</h2>
        <span>Your visits, reminders, and released information stay together.</span>
      </section>
      <div className={styles.metrics}>
        <MetricTile
          detail="Scheduled appointments"
          label="Upcoming visits"
          value={
            appointments.data
              ? appointments.data.items.length + (appointments.data.hasMore ? '+' : '')
              : '—'
          }
        />
        <MetricTile
          detail="Released items only"
          label="My records"
          value={records.data?.length ?? '—'}
        />
        <MetricTile
          detail="Unread messages"
          label="Inbox"
          value={notifications?.unreadCount ?? '—'}
        />
      </div>
      {nextAppointment ? (
        <Card className={styles.nextVisit} title="Next appointment">
          <div className={styles.visitBody}>
            <div className={styles.visitIcon}>
              <CalendarCheck2 aria-hidden="true" size={24} />
            </div>
            <div className={styles.visitInfo}>
              <StatusBadge status={nextAppointment.status} />
              <h3>{nextAppointment.doctor}</h3>
              <p>
                {nextAppointment.localStart.replace('T', ' ').slice(0, 16)} · {nextAppointment.type}{' '}
                · Scheduled fee {nextAppointment.fee} {nextAppointment.currency}
              </p>
            </div>
            <Link
              aria-label="View appointments"
              className={styles.arrowLink}
              to="/workspace/patient/appointments"
            >
              <ArrowRight aria-hidden="true" />
            </Link>
          </div>
        </Card>
      ) : (
        <Card className={styles.nextVisit} title="Your next appointment">
          <p className={styles.quiet}>
            {appointments.loading
              ? 'Loading appointments…'
              : appointments.error || 'Nothing is scheduled yet. Start by finding a doctor.'}
          </p>
          <Button onClick={() => navigate('/workspace/patient/directory')} variant="primary">
            Book a visit
          </Button>
        </Card>
      )}
      <div className={styles.links}>
        <Link className={styles.linkRow} to="/workspace/patient/directory">
          <span className={styles.linkIcon}>
            <HeartPulse aria-hidden="true" size={20} />
          </span>
          <span>
            <strong>Find a doctor</strong>
            <small>Explore specialties and available times.</small>
          </span>
          <ArrowRight aria-hidden="true" size={18} />
        </Link>
        <Link className={styles.linkRow} to="/workspace/patient/inbox">
          <span className={styles.linkIcon}>
            <Inbox aria-hidden="true" size={20} />
          </span>
          <span>
            <strong>Check your inbox</strong>
            <small>Review reminders and contact updates.</small>
          </span>
          <ArrowRight aria-hidden="true" size={18} />
        </Link>
      </div>
    </div>
  );
}
