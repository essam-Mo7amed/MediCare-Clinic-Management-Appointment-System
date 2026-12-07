import { useDemo } from '@/app/DemoProvider.jsx';
import styles from './DoctorSummary.module.css';

export default function DoctorSummary({ booked }) {
  const { data } = useDemo();
  const doctor = data.doctors[0];
  const initials = doctor.name.split(' ').map((part) => part[0]).join('').replace('.', '').slice(0, 2);
  return (
    <div className={styles.summary}>
      <div aria-label={doctor.name} className={styles.avatar} role="img">
        {initials}
      </div>
      <div className={styles.info}>
        <span className={styles.specialty}>{doctor.specialization}</span>
        <h2 id="preview-title">{doctor.name}</h2>
      </div>
      <span aria-live="polite" className={styles.availability}>
        <span aria-hidden="true" className={styles.statusDot} />
        {booked ? 'Confirmed' : 'Open today'}
      </span>
    </div>
  );
}
