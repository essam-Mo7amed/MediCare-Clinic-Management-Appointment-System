import { useLanguage } from '@/app/language.js';
import styles from './DoctorSummary.module.css';

export default function DoctorSummary({ doctor, available }) {
  const { t } = useLanguage();
  return (
    <div className={styles.summary}>
      <div aria-label={doctor.displayName} className={styles.avatar} role="img">
        {doctor.displayName.slice(0, 1)}
      </div>
      <div className={styles.info}>
        <span className={styles.specialty}>{doctor.specializationName}</span>
        <h2 id="preview-title">{doctor.displayName}</h2>
      </div>
      <span aria-live="polite" className={styles.availability}>
        <span aria-hidden="true" className={styles.statusDot} />
        {t(available ? 'Times available' : 'Clinic schedule')}
      </span>
    </div>
  );
}
