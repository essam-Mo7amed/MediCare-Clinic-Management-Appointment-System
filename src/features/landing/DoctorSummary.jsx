import styles from './DoctorSummary.module.css';

export default function DoctorSummary({ booked }) {
  return (
    <div className={styles.summary}>
      <div aria-label="Dr. Yasmine Karim" className={styles.avatar} role="img">
        YK
      </div>
      <div className={styles.info}>
        <span className={styles.specialty}>Cardiology</span>
        <h2 id="preview-title">Dr. Yasmine Karim</h2>
      </div>
      <span aria-live="polite" className={styles.availability}>
        <span aria-hidden="true" className={styles.statusDot} />
        {booked ? 'Confirmed' : 'Open today'}
      </span>
    </div>
  );
}
