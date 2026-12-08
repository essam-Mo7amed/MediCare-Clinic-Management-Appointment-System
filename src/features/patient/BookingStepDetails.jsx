import { Form } from 'react-bootstrap';
import FormField from '@/components/ui/FormField.jsx';
import styles from './BookingStepDetails.module.css';

export default function BookingStepDetails({ doctor, duration, fee, isStaff, onChange, values }) {
  return (
    <div className={styles.formGrid}>
      {isStaff && (
        <FormField id="booking-patient" label="Patient name" required>
          <Form.Control
            onChange={(event) => onChange('patient', event.target.value)}
            required
            value={values.patient}
          />
        </FormField>
      )}
      <section aria-labelledby="booking-current-terms" className={styles.terms}>
        <h2 id="booking-current-terms">Review the current terms</h2>
        <p>
          <strong>
            {doctor?.name} · {values.type}
          </strong>
        </p>
        <p>
          {values.slot}–{getEndTime(values.slot, duration)} · {duration} min ·{' '}
          {fee ?? 'Fee not configured'} EGP · INITIAL SETTING example
        </p>
        <p>Current example window: 2 hours minimum and 30 days maximum, inclusive.</p>
        <Form.Check
          aria-describedby="booking-terms-help"
          checked={values.termsAccepted}
          id="booking-terms"
          label="I reviewed the displayed start and end, type, fee, and terms."
          onChange={(event) => onChange('termsAccepted', event.target.checked)}
          required
          type="checkbox"
        />
        <Form.Text id="booking-terms-help">
          Terms must be reviewed again if the current offer changes.
        </Form.Text>
      </section>
    </div>
  );
}

function getEndTime(slot, durationMinutes) {
  if (!slot) return '—';
  const [hours, minutes] = slot.split(' ').at(-1).split(':').map(Number);
  const endMinutes = hours * 60 + minutes + durationMinutes;
  return `${String(Math.floor(endMinutes / 60) % 24).padStart(2, '0')}:${String(endMinutes % 60).padStart(2, '0')}`;
}
