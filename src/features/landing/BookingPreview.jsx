import { CalendarDays, Clock3 } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useResource } from '@/hooks/useResource.js';
import { useAuth } from '@/app/AuthProvider.jsx';
import BookingDialog from '@/features/patient/BookingDialog.jsx';
import DoctorSummary from './DoctorSummary.jsx';
import styles from './BookingPreview.module.css';

export default function BookingPreview() {
  const navigate = useNavigate();
  const { session } = useAuth();
  const [selectedDate, setSelectedDay] = useState('');
  const [selectedTime, selectTime] = useState('');
  const [review, setReview] = useState(null);
  const [revision, setRevision] = useState(0);
  const doctors = useResource('/Doctors');
  const doctor = doctors.data?.[0];
  const terms = useResource(
    doctor && '/scheduling/doctor/' + doctor.doctorId + '/terms',
    undefined,
    revision,
  );
  const offering = terms.data?.offerings.find((item) => item.typeId === 1);
  const today = terms.data?.today;
  const days = today
    ? Array.from({ length: 4 }, (_, index) => {
        const date = new Date(today + 'T12:00:00Z');
        date.setUTCDate(date.getUTCDate() + index);
        return date.toISOString().slice(0, 10);
      })
    : [];
  const selectedDay = days.includes(selectedDate) ? selectedDate : today;
  const schedule = useResource(
    selectedDay &&
      offering &&
      '/Availability/doctor/' +
        doctor.doctorId +
        '?date=' +
        selectedDay +
        '&typeId=' +
        offering.typeId,
    undefined,
    revision,
  );
  const slots = schedule.data?.availableSlots || [];
  const slot = slots.find((item) => item.startUtc === selectedTime) || slots[0];
  const error = doctors.error || terms.error || schedule.error;
  const patient = session?.roles.includes('patient');

  return (
    <article
      aria-labelledby="preview-title"
      className={`${styles.card} booking-preview--enter`}
      id="booking-preview-anchor"
      tabIndex={-1}
    >
      {doctor ? (
        <DoctorSummary doctor={doctor} available={slots.length > 0} />
      ) : (
        <h2 id="preview-title">Clinic directory</h2>
      )}
      {(doctors.loading || terms.loading || schedule.loading) && (
        <p role="status">Loading availability…</p>
      )}
      {error && <p role="alert">{error}</p>}
      {doctors.data?.length === 0 && <p>No doctors are currently listed.</p>}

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
              key={new Date(day + 'T12:00:00Z').toLocaleDateString(undefined, {
                weekday: 'short',
                day: 'numeric',
                timeZone: 'UTC',
              })}
              onClick={() => {
                setSelectedDay(day);
                selectTime('');
              }}
              type="button"
            >
              {new Date(day + 'T12:00:00Z').toLocaleDateString(undefined, {
                weekday: 'short',
                day: 'numeric',
                timeZone: 'UTC',
              })}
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
          {slots.map((time) => {
            const selected = slot?.startUtc === time.startUtc;
            return (
              <button
                aria-pressed={selected}
                className={`${styles.time} ${selected ? `${styles.timeSelected} slot-pill--selected` : ''}`}
                key={time.startUtc}
                onClick={() => selectTime(time.startUtc)}
                type="button"
              >
                {time.startDateTime.slice(11, 16)}
              </button>
            );
          })}
        </div>
      </div>

      {schedule.data && !slots.length && <p>No available times for this date.</p>}
      {offering && (
        <div className={styles.visitDetails}>
          <div>
            <span className={styles.consultation}>
              {offering.name}, {offering.durationMinutes} min
            </span>
            {slot && (
              <span className={styles.visitTime}>
                <Clock3 aria-hidden="true" size={14} /> {selectedDay} at{' '}
                {slot.startDateTime.slice(11, 16)}
              </span>
            )}
          </div>
          <strong>
            {offering.fee} {offering.currency}
          </strong>
        </div>
      )}
      <button
        className={styles.confirm}
        disabled={!slot || (session && !patient)}
        type="button"
        onClick={() =>
          patient ? setReview({ doctor, offering, terms: terms.data, slot }) : navigate('/access')
        }
      >
        {session ? 'Review booking' : 'Sign in to book'}
      </button>
      <Link to="/directory">Browse all doctors</Link>
      {review && patient && (
        <BookingDialog
          review={review}
          onHide={() => setReview(null)}
          refresh={() => setRevision((value) => value + 1)}
        />
      )}
    </article>
  );
}
