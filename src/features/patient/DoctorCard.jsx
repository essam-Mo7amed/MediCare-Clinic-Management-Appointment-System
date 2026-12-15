import { useLanguage } from '@/app/language.js';
import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { Button, Card } from '@/components/ui/index.js';
import { useResource } from '@/hooks/useResource.js';
import BookingDialog from './BookingDialog.jsx';
import { useAuth } from '@/app/AuthProvider.jsx';
import styles from './DoctorCard.module.css';

export default function DoctorCard({ doctor, assistedPatient }) {
  const { t } = useLanguage();
  const auth = useAuth();
  const patient =
    auth?.session?.roles.includes('patient') ||
    (assistedPatient && auth?.session?.roles.includes('receptionist'));
  const [review, setReview] = useState(null);
  const [revision, setRevision] = useState(0);
  const [open, setOpen] = useState(false);
  const [highlight, setHighlight] = useState('');
  const [selectedType, setType] = useState('');
  const [selectedDate, setDate] = useState('');
  const detail = useResource(open ? '/Doctors/' + doctor.doctorId : null);
  const terms = useResource(
    open ? '/scheduling/doctor/' + doctor.doctorId + '/terms' : null,
    undefined,
    revision,
  );
  const offerings = terms.data?.offerings || [];
  const offering = offerings.find((x) => String(x.typeId) === selectedType) || offerings[0];
  const date = selectedDate || terms.data?.today || '';
  const slots = useResource(
    open && date && offering
      ? '/Availability/doctor/' + doctor.doctorId + '?date=' + date + '&typeId=' + offering.typeId
      : null,
    undefined,
    revision,
  );
  const profile = detail.data || doctor;
  return (
    <Card className={styles.card}>
      <div className={styles.top}>
        <span className={styles.avatar} aria-hidden="true">
          {profile.displayName.slice(0, 1)}
        </span>
        <div className={styles.identity}>
          <h2>{profile.displayName}</h2>
          <p>{profile.specializationName}</p>
        </div>
      </div>
      <p>{profile.city}</p>
      <Button onClick={() => setOpen(!open)}>
        {t(open ? 'Hide details' : 'View details and times')}
      </Button>
      {open && (
        <>
          {terms.loading && <p role="status">{t('Loading appointment terms…')}</p>}
          {terms.error && <p role="alert">{terms.error}</p>}
          {terms.data && !offering && <p>{t('No appointment types are currently offered.')}</p>}
          {offering && (
            <>
              <Form.Group controlId={'type-' + doctor.doctorId}>
                <Form.Label>{t('Appointment type')}</Form.Label>
                <Form.Select value={offering.typeId} onChange={(e) => setType(e.target.value)}>
                  {offerings.map((type) => (
                    <option key={type.typeId} value={type.typeId}>
                      {t(type.name)}
                    </option>
                  ))}
                </Form.Select>
              </Form.Group>
              <p>
                {offering.durationMinutes} {t('minutes')} · {offering.fee.toFixed(2)}{' '}
                {offering.currency}
              </p>
              {offering.typeId === 2 && (
                <p>{t('Follow-up eligibility must be confirmed before booking.')}</p>
              )}
              <Form.Group controlId={'date-' + doctor.doctorId}>
                <Form.Label>{t('Availability date')}</Form.Label>
                <Form.Control
                  type="date"
                  min={terms.data.today}
                  value={date}
                  onChange={(e) => setDate(e.target.value)}
                />
              </Form.Group>
              <small>
                {t('Clinic time')} ({terms.data.timeZoneId})
              </small>
            </>
          )}
          {(detail.loading || slots.loading) && <p role="status">{t('Loading…')}</p>}
          {(detail.error || slots.error) && <p role="alert">{detail.error || slots.error}</p>}
          {slots.data && (
            <>
              {slots.data.availableSlots.length ? (
                <div className={styles.slots}>
                  {slots.data.availableSlots.map((s) => {
                    const key = offering.typeId + '/' + s.startUtc;
                    return (
                      <button
                        key={key}
                        type="button"
                        className={styles.slot + ' ' + (key === highlight ? styles.selected : '')}
                        aria-pressed={key === highlight}
                        onClick={() => {
                          setHighlight(key);
                          if (patient)
                            setReview({ doctor: profile, offering, slot: s, terms: terms.data });
                        }}
                      >
                        {s.startDateTime.slice(11, 16)} – {s.endDateTime.slice(11, 16)}
                      </button>
                    );
                  })}
                </div>
              ) : (
                <p>{t('No available times for this date.')}</p>
              )}
              {!patient && (
                <p className={styles.disclosure}>{t('Sign in with a patient account to book.')}</p>
              )}
            </>
          )}
        </>
      )}
      {review && patient && (
        <BookingDialog
          review={review}
          assistedPatient={assistedPatient}
          onHide={() => setReview(null)}
          refresh={() => setRevision((r) => r + 1)}
        />
      )}
    </Card>
  );
}
