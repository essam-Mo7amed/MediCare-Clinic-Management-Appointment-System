import { useLanguage } from '@/app/language.js';
import { useRef, useState } from 'react';
import { Alert, Button, Form, Modal } from 'react-bootstrap';
import { useAuth } from '@/app/AuthProvider.jsx';

export default function BookingDialog({ review, onHide, refresh, assistedPatient }) {
  const { ar, t } = useLanguage();
  const { request } = useAuth();
  const [consent, setConsent] = useState(false);
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  const [conflict, setConflict] = useState(false);
  const [error, setError] = useState('');
  const [receipt, setReceipt] = useState(null);
  const [submitted, setSubmitted] = useState(null);
  const lock = useRef(false);
  const { doctor, offering, slot, terms } = review;

  const agreed = receipt || offering;
  const policy = receipt?.policy || terms;

  async function confirm() {
    if (lock.current || !consent || conflict || receipt) return;
    lock.current = true;
    setBusy(true);
    setError('');
    try {
      const body = submitted || {
        doctorId: doctor.doctorId,
        typeId: offering.typeId,
        startUtc: slot.startUtc,
        termsVersion: offering.termsVersion,
        consent,
        notes,
        idempotencyKey: crypto.randomUUID(),
      };
      setSubmitted(body);
      const saved = await request(
        assistedPatient ? '/desk/patients/' + assistedPatient.id + '/bookings' : '/bookings',
        { method: 'POST', body },
      );
      if (!saved?.reference)
        throw new Error('Confirmation could not be read. Retry to verify your booking.');
      setReceipt(saved);
      refresh();
    } catch (e) {
      setError(e.message);
      if (e.status === 409) {
        setConflict(true);
        refresh();
      }
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }

  return (
    <Modal
      show
      onHide={busy ? undefined : onHide}
      backdrop={busy ? 'static' : true}
      keyboard={!busy}
    >
      <Modal.Header closeButton={!busy}>
        <Modal.Title>{t(receipt ? 'Appointment confirmed' : 'Review appointment')}</Modal.Title>
      </Modal.Header>
      <Modal.Body>
        <h3>{doctor.displayName}</h3>
        <p>
          {receipt?.type || offering.name} · {agreed.durationMinutes} {t('minutes')} ·{' '}
          {agreed.fee.toFixed(2)} {agreed.currency}
        </p>
        <p>
          {slot.startDateTime.slice(0, 10)} · {slot.startDateTime.slice(11, 16)} –{' '}
          {slot.endDateTime.slice(11, 16)} ({policy.timeZoneId})
        </p>
        <p>
          {ar ? (
            <>
              احجز قبل الموعد بـ {policy.noticeHours} ساعة على الأقل وحتى {policy.horizonDays} يومًا
              مقدمًا. يجب الإلغاء قبل الموعد بـ {policy.cancellationHours} ساعة على الأقل.
            </>
          ) : (
            <>
              Book at least {policy.noticeHours} hours ahead and up to {policy.horizonDays} days in
              advance. Cancellation requires {policy.cancellationHours} hours’ notice.
            </>
          )}
        </p>
        {receipt ? (
          <p>
            {t('Booking reference')} <strong>{receipt.reference}</strong>
          </p>
        ) : (
          <>
            <Form.Group controlId="booking-notes">
              <Form.Label>{t('Appointment notes (optional)')}</Form.Label>
              <Form.Control
                as="textarea"
                maxLength={2000}
                disabled={!!submitted}
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
              />
            </Form.Group>
            <Form.Check
              id="booking-consent"
              label={
                assistedPatient
                  ? ar
                    ? 'يوافق ' + assistedPatient.name + ' صراحة على شروط الموعد'
                    : assistedPatient.name + ' explicitly agrees to these appointment terms'
                  : t('I agree to these appointment terms')
              }
              checked={consent}
              disabled={!!submitted}
              onChange={(e) => setConsent(e.target.checked)}
            />
          </>
        )}
        {error && <Alert variant="warning">{error}</Alert>}
      </Modal.Body>
      <Modal.Footer>
        <Button variant="secondary" disabled={busy} onClick={onHide}>
          {t(conflict ? 'Review updated times' : 'Close')}
        </Button>
        {!receipt && !conflict && (
          <Button disabled={!consent || busy} onClick={confirm}>
            {t(busy ? 'Booking…' : submitted ? 'Retry booking' : 'Confirm booking')}
          </Button>
        )}
      </Modal.Footer>
    </Modal>
  );
}
