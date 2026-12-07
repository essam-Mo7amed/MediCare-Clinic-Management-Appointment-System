import { ArrowRight, CalendarCheck2, HeartPulse, Inbox } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button, Card, MetricTile, StatusBadge } from '@/components/ui/index.js';
import styles from './PatientHome.module.css';

export default function PatientHome({ onBook, onBookFollowup }) {
  const { appointments, data, followups } = useDemo();
  const confirmed = appointments.filter((item) => item.status === 'Confirmed');
  const nextAppointment = confirmed[0];
  const followup = followups.find((item) => item.patient === data.defaultPatientName && item.status === 'Available');

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Patient overview</p>
        <h2>Care, with a clearer next step.</h2>
        <span>Your visits, reminders, and released information stay together.</span>
      </section>
      <div className={styles.metrics}>
        <MetricTile
          detail="Current example list"
          label="Upcoming visits"
          value={confirmed.length}
        />
        <MetricTile detail="Released items only" label="My records" value={data.patientRecordPreview ? 1 : 0} />
        <MetricTile detail="Messages stay in-app" label="Inbox" value={data.inbox.length} />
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
                {nextAppointment.start} · {nextAppointment.type} · Scheduled fee{' '}
                {nextAppointment.fee} EGP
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
          <p className={styles.quiet}>Nothing is scheduled yet. Start by finding a doctor.</p>
          <Button onClick={onBook} variant="primary">
            Book a visit
          </Button>
        </Card>
      )}
      {followup && (
        <Card className={styles.nextVisit} title="Recommended follow-up">
          <div className={styles.visitBody}>
            <div className={styles.visitInfo}>
              <StatusBadge status="Available" />
              <h3>{followup.doctor}</h3>
              <p>{followup.durationMinutes} min · {followup.fee} EGP example · recommendation is bound to this doctor.</p>
            </div>
            <Button onClick={() => onBookFollowup(followup)} variant="primary">Book follow-up</Button>
          </div>
        </Card>
      )}
      <div className={styles.links}>
        <Link className={styles.linkRow} to="/workspace/patient/directory">
          <span className={styles.linkIcon}>
            <HeartPulse aria-hidden="true" size={20} />
          </span>
          <span>
            <strong>Find a doctor</strong>
            <small>Explore specialties and example times.</small>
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
