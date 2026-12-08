import styles from './BookingStepReview.module.css';

export default function BookingStepReview({ duration, doctor, fee, isStaff, values }) {
  const end = getEndTime(values.slot, duration);
  return (
    <section aria-labelledby="booking-review-title" className={styles.review}>
      <h2 id="booking-review-title">Review your visit</h2>
      <dl>
        <div>
          <dt>Doctor</dt>
          <dd>{doctor?.name}</dd>
        </div>
        {isStaff && (
          <div>
            <dt>Patient</dt>
            <dd>{values.patient}</dd>
          </div>
        )}
        <div>
          <dt>Time</dt>
          <dd>
            {values.slot}–{end}
          </dd>
        </div>
        <div>
          <dt>Visit type</dt>
          <dd>
            {values.type} · {duration} min
          </dd>
        </div>
        <div>
          <dt>Example fee</dt>
          <dd>{fee} EGP</dd>
        </div>
      </dl>
      <p>
        Confirmation is simulated only. The clinic will recheck availability and current terms at
        confirmation.
      </p>
    </section>
  );
}

function getEndTime(slot, durationMinutes) {
  const [hours, minutes] = slot.split(' ').at(-1).split(':').map(Number);
  const endMinutes = hours * 60 + minutes + durationMinutes;
  return `${String(Math.floor(endMinutes / 60) % 24).padStart(2, '0')}:${String(endMinutes % 60).padStart(2, '0')}`;
}
