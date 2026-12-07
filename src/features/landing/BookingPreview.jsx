import { CalendarDays, Check, Clock3 } from 'lucide-react';
import { useState } from 'react';
import { useDemo } from '@/app/DemoProvider.jsx';
import DoctorSummary from './DoctorSummary.jsx';
import styles from './BookingPreview.module.css';

export default function BookingPreview() {
  const { data } = useDemo();
  const days = data.landingPreview.days;
  const times = data.landingPreview.times;
  const doctor = data.doctors[0];
  const [selectedDay, setSelectedDay] = useState(days[0]);
  const [selectedTime, setSelectedTime] = useState(times[0]);
  const [booked, setBooked] = useState(false);

  function selectTime(time) {
    setSelectedTime(time);
    setBooked(false);
  }

  return (
    <article
      aria-labelledby="preview-title"
      className={`${styles.card} booking-preview--enter`}
      id="booking-preview-anchor"
      tabIndex={-1}
    >
      <DoctorSummary booked={booked} />

      <div className={styles.selection}>
        <div className={styles.sectionHeading}>
          <span>Choose a day</span>
          <CalendarDays aria-hidden="true" size={17} />
        </div>
        <div aria-label="Choose a day" className={styles.days} role="group">
          {days.map((day) => (
            <button
              aria-pressed={selectedDay === day}
              className={`${styles.day} ${selectedDay === day ? styles.daySelected : ''}`}
              key={day}
              onClick={() => {
                setSelectedDay(day);
                setBooked(false);
              }}
              type="button"
            >
              {day}
            </button>
          ))}
        </div>
      </div>

      <div className={styles.selection}>
        <div className={styles.sectionHeading}>
          <span>Available times</span>
          <span className={styles.timeZone}>Clinic time</span>
        </div>
        <div aria-label="Choose an appointment time" className={styles.times} role="group">
          {times.map((time) => {
            const selected = selectedTime === time;
            return (
              <button
                aria-pressed={selected}
                className={`${styles.time} ${selected ? styles.timeSelected : ''}`}
                key={time}
                onClick={() => selectTime(time)}
                type="button"
              >
                {time}
              </button>
            );
          })}
        </div>
      </div>

      <div className={styles.visitDetails}>
        <div>
          <span className={styles.consultation}>Consultation, {data.settings.consultationDurationMinutes} min</span>
          <span className={styles.visitTime}>
            <Clock3 aria-hidden="true" size={14} /> {selectedDay} at {selectedTime}
          </span>
        </div>
        <strong>{doctor.fee} EGP</strong>
      </div>

      <button
        aria-live="polite"
        className={styles.confirm}
        onClick={() => setBooked(true)}
        type="button"
      >
        {booked ? (
          <>
            Booked <Check aria-hidden="true" size={19} />
          </>
        ) : (
          'Confirm booking'
        )}
      </button>
      <p className={styles.disclosure}>
        A displayed time is not a reservation. Confirmation is simulated only.
      </p>
      {booked && (
        <p aria-live="polite" className={styles.result} role="status">
          This is a simulated confirmation. No real appointment was booked.
        </p>
      )}
    </article>
  );
}
