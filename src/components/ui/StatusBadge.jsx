import { useLanguage } from '@/app/language.js';
import styles from './StatusBadge.module.css';

const tones = {
  Confirmed: 'success',
  Completed: 'success',
  Finished: 'success',
  Finalized: 'success',
  Pending: 'warning',
  'Checked in': 'warning',
  Draft: 'warning',
  Queued: 'warning',
  'Awaiting contact': 'warning',
  Cancelled: 'danger',
  Failed: 'danger',
  'No-show': 'danger',
  Voided: 'danger',
  'In consultation': 'info',
  Released: 'info',
  Current: 'neutral',
};

export default function StatusBadge({ status }) {
  const { t } = useLanguage();
  const tone = tones[status.split('·')[0].trim()] ?? 'neutral';
  return (
    <span className={`${styles.badge} ${styles[tone]}`}>
      <span aria-hidden="true" className={styles.dot} />
      <span>{t(status)}</span>
    </span>
  );
}
