import { Form } from 'react-bootstrap';
import FormField from '@/components/ui/FormField.jsx';
import styles from './BookingStepDoctor.module.css';

export default function BookingStepDoctor({
  boundaryOptions,
  doctors,
  duration,
  firstField,
  followupDoctor,
  followupEligible = false,
  onChange,
  values,
}) {
  const selectedDoctor = doctors.find((doctor) => doctor.name === values.doctor);

  function changeDoctor(event) {
    const nextDoctor = doctors.find((doctor) => doctor.name === event.target.value);
    onChange('doctor', event.target.value);
    onChange('slot', nextDoctor?.slots[0] ?? '');
  }

  return (
    <div className={styles.formGrid}>
      <FormField id="booking-doctor" label="Doctor" required>
        <Form.Select disabled={Boolean(followupDoctor)} ref={firstField} onChange={changeDoctor} value={values.doctor}>
          {doctors
          .filter((doctor) => !followupDoctor || doctor.name === followupDoctor)
          .filter((doctor) => doctor.fee != null)
            .map((doctor) => (
              <option key={doctor.name} value={doctor.name}>
                {doctor.name} · {doctor.specialization}
              </option>
            ))}
        </Form.Select>
      </FormField>
      <FormField id="booking-type" label="Appointment type" required>
        <Form.Select disabled={followupEligible} onChange={(event) => onChange('type', event.target.value)} value={values.type}>
          {followupEligible ? <option value="Follow-up">Follow-up · {duration} min</option> : <option value="Consultation">Consultation · {duration} min</option>}
        </Form.Select>
      </FormField>
      <FormField id="booking-slot" label="Published time" required>
        <Form.Select onChange={(event) => onChange('slot', event.target.value)} value={values.slot}>
          {selectedDoctor?.slots.map((slot) => (
            <option key={slot} value={slot}>
              {slot}
            </option>
          ))}
        </Form.Select>
      </FormField>
      <FormField id="booking-boundary" label="Boundary example">
        <Form.Select
          onChange={(event) => onChange('boundary', event.target.value)}
          value={values.boundary}
        >
          {boundaryOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
        </Form.Select>
      </FormField>
      <div className={styles.boundary}>
        <strong>Booking window</strong>
        <p>
          2 hours minimum, 30 rolling days maximum (inclusive); 5-minute grid; full duration must
          fit. Server time decides. No staff override.
        </p>
        <p>
          10:30 now → 11:00 is rejected. 10:30 → 12:30 meets the exact two-hour minimum. Exactly 30
          days is within the inclusive maximum; 30 days + 5 minutes is outside it.
        </p>
      </div>
    </div>
  );
}
