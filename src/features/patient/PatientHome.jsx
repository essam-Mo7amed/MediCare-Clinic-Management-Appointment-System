import { useLanguage } from '@/app/language.js';
import { ArrowRight, CalendarCheck2, HeartPulse, Inbox } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { useNotifications } from '@/app/NotificationProvider.jsx';
import { Button, Card, MetricTile, StatusBadge } from '@/components/ui/index.js';
import styles from './PatientHome.module.css';

export default function PatientHome() {
  const { t } = useLanguage();
  const navigate = useNavigate();
  const { request } = useAuth();
  const notifications = useNotifications();
  const appointments = useResource('/appointments/mine?view=upcoming&page=1', request);
  const records = useResource('/clinical/patients/me/records', request);
  const nextAppointment = appointments.data?.items[0];
  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>{t('Patient overview')}</p>
        <h2>{t('Care, with a clearer next step.')}</h2>
        <span>{t('Your visits, reminders, and released information stay together.')}</span>
      </section>
      <div className={styles.metrics}>
        <MetricTile
          detail={t('Scheduled appointments')}
          label={t('Upcoming visits')}
          value={
            appointments.data
              ? appointments.data.items.length + (appointments.data.hasMore ? '+' : '')
              : '—'
          }
        />
        <MetricTile
          detail={t('Released items only')}
          label={t('My records')}
          value={records.data?.length ?? '—'}
        />
        <MetricTile
          detail={t('Unread messages')}
          label={t('Inbox')}
          value={notifications?.unreadCount ?? '—'}
        />
      </div>
      {nextAppointment ? (
        <Card className={styles.nextVisit} title={t('Next appointment')}>
          <div className={styles.visitBody}>
            <div className={styles.visitIcon}>
              <CalendarCheck2 aria-hidden="true" size={24} />
            </div>
            <div className={styles.visitInfo}>
              <StatusBadge status={nextAppointment.status} />
              <h3>{nextAppointment.doctor}</h3>
              <p>
                {nextAppointment.localStart.replace('T', ' ').slice(0, 16)} · {nextAppointment.type}{' '}
                · {t('Scheduled fee')} {nextAppointment.fee} {nextAppointment.currency}
              </p>
            </div>
            <Link
              aria-label={t('View appointments')}
              className={styles.arrowLink}
              to="/workspace/patient/appointments"
            >
              <ArrowRight aria-hidden="true" />
            </Link>
          </div>
        </Card>
      ) : (
        <Card className={styles.nextVisit} title={t('Your next appointment')}>
          <p className={styles.quiet}>
            {appointments.loading
              ? t('Loading appointments…')
              : appointments.error || t('Nothing is scheduled yet. Start by finding a doctor.')}
          </p>
          <Button onClick={() => navigate('/workspace/patient/directory')} variant="primary">
            {t('Book a visit')}
          </Button>
        </Card>
      )}
      <div className={styles.links}>
        <Link className={styles.linkRow} to="/workspace/patient/directory">
          <span className={styles.linkIcon}>
            <HeartPulse aria-hidden="true" size={20} />
          </span>
          <span>
            <strong>{t('Find a doctor')}</strong>
            <small>{t('Explore specialties and available times.')}</small>
          </span>
          <ArrowRight aria-hidden="true" size={18} />
        </Link>
        <Link className={styles.linkRow} to="/workspace/patient/inbox">
          <span className={styles.linkIcon}>
            <Inbox aria-hidden="true" size={20} />
          </span>
          <span>
            <strong>{t('Check your inbox')}</strong>
            <small>{t('Review reminders and contact updates.')}</small>
          </span>
          <ArrowRight aria-hidden="true" size={18} />
        </Link>
      </div>
    </div>
  );
}
