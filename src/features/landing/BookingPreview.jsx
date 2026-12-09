import { useResource } from '@/hooks/useResource.js';
import DoctorCard from '@/features/patient/DoctorCard.jsx';
import styles from './BookingPreview.module.css';

export default function BookingPreview() {
  const doctors = useResource('/Doctors');
  if (doctors.data?.length) return <DoctorCard doctor={doctors.data[0]} />;
  return (
    <section className={styles.card} aria-label="Clinic directory">
      <h2>Clinic directory</h2>
      {doctors.error ? (
        <p role="alert">{doctors.error}</p>
      ) : (
        <p role="status">
          {doctors.loading ? 'Loading doctors…' : 'No doctors are currently listed.'}
        </p>
      )}
    </section>
  );
}
