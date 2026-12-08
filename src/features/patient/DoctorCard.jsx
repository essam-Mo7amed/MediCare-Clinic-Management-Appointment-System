import { ArrowRight, Clock3 } from 'lucide-react';
import { Button, Card } from '@/components/ui/index.js';
import styles from './DoctorCard.module.css';

export default function DoctorCard({ doctor, onBook, selectedSlot, onSelectSlot }) {
  const initials = doctor.name
    .split(' ')
    .slice(1)
    .map((part) => part[0])
    .join('')
    .replace('.', '')
    .slice(0, 2);

  return (
    <Card className={styles.card}>
      <div className={styles.top}>
        <span aria-label={doctor.name} className={styles.avatar} role="img">
          {initials || 'D'}
        </span>
        <div className={styles.identity}>
          <h2>{doctor.name}</h2>
          <p>{doctor.specialization}</p>
        </div>
      </div>
      <p className={styles.types}>{doctor.types}</p>
      <div className={styles.fee}>
        <span>Consultation</span>
        <strong>{doctor.fee == null ? 'Fee not configured' : `${doctor.fee} EGP`}</strong>
      </div>
      <div className={styles.slotHeading}>
        <span>Example times</span>
        <Clock3 aria-hidden="true" size={16} />
      </div>
      {doctor.slots.length ? (
        <div className={styles.slots}>
          {doctor.slots.map((slot) => (
            <button
              aria-pressed={selectedSlot === slot}
              className={`${styles.slot} ${selectedSlot === slot ? styles.selected : ''} ${selectedSlot === slot ? 'slot-pill--selected' : ''}`}
              key={slot}
              onClick={() => onSelectSlot(slot)}
              type="button"
            >
              {slot}
            </button>
          ))}
        </div>
      ) : (
        <p className={styles.noSlots}>No published times are shown.</p>
      )}
      <p className={styles.disclosure}>A shown time is not a reservation.</p>
      <Button
        className={styles.bookButton}
        disabled={doctor.fee == null}
        onClick={onBook}
        variant="primary"
      >
        Choose doctor <ArrowRight aria-hidden="true" size={17} />
      </Button>
    </Card>
  );
}
