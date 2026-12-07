import { useState } from 'react';
import { Alert, Form, Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { canCancelByPatient } from '@/logic/cancellation.js';
import { canReplaceAppointmentByPatient, resolveReschedule } from '@/logic/reschedule.js';
import { getDemoEndTime } from '@/logic/booking.js';
import { Button } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './AppointmentActionDialog.module.css';

export default function AppointmentActionDialog({ action, appointment, onHide }) {
  const [scenario, setScenario] = useState('eligible');
  const [cutoff, setCutoff] = useState('allowed');
  const [message, setMessage] = useState('');
  const { data, updateAppointment } = useDemo();
  const { showToast } = useToast();
  const isReschedule = action === 'reschedule';

  function confirm() {
    if (isReschedule) {
      const example = data.bookingExamples.reschedule;
      const currentTime = cutoff === 'late' ? example.lateNow : example.allowedNow;
      if (!canReplaceAppointmentByPatient(currentTime, example.originalStart)) {
        setMessage('Self-service rescheduling is unavailable after the cutoff measured from the original start. Your appointment remains unchanged.');
        return;
      }
    }
    if (isReschedule && scenario === 'lost') {
      const result = resolveReschedule(appointment, { start: 'Mon 11:00' }, false);
      setMessage(
        result.appointment === appointment
          ? 'Replacement failed: slot lost / original stale. Your original appointment and saved terms remain unchanged.'
          : 'The replacement could not be completed.',
      );
      return;
    }

    if (!isReschedule) {
      const example = data.bookingExamples.cancellation;
      const currentTime = scenario === 'late' ? example.lateNow : example.exactNow;
      if (!canCancelByPatient(currentTime, example.originalStart)) {
        setMessage(
          'Self-service is not available after the 24-hour cutoff. Contact reception; the appointment remains unchanged.',
        );
        return;
      }
    }

    if (isReschedule) {
      const replacementStart = data.bookingExamples.reschedule.replacementStart;
      const result = resolveReschedule(appointment, { start: replacementStart }, true);
      updateAppointment(appointment.ref, { start: result.appointment.start, end: getDemoEndTime(replacementStart, 30) });
      onHide();
      showToast(
        'Reschedule simulated. The prior version and saved terms would remain in history; no backend was changed.',
        'success',
      );
      return;
    }

    updateAppointment(appointment.ref, { status: 'Cancelled' });
    onHide();
    showToast(
      'Cancellation simulated. No real appointment was changed or reminder sent.',
      'success',
    );
  }

  return (
    <Modal
      aria-describedby="appointment-action-description"
      aria-labelledby="appointment-action-title"
      centered
      onHide={onHide}
      show={Boolean(action && appointment)}
    >
      <Modal.Header closeButton>
        <Modal.Title id="appointment-action-title">
          {isReschedule ? 'Reschedule appointment' : 'Cancel appointment'}
        </Modal.Title>
      </Modal.Header>
      <Modal.Body>
        <p id="appointment-action-description">
          {isReschedule
            ? 'The cutoff uses the original appointment start. If the replacement fails, your original time and terms stay active.'
            : 'The inclusive patient cancellation cutoff is 24 hours before the original start.'}
        </p>
        <div className={styles.summary}>
          <strong>{appointment?.doctor}</strong>
          <span>
            {appointment?.start} · {appointment?.type}
          </span>
          <span>Saved fee {appointment?.fee} EGP</span>
        </div>
        {isReschedule ? (
          <>
            <Form.Group controlId="reschedule-cutoff">
              <Form.Label>Original-start cutoff</Form.Label>
              <Form.Select onChange={(event) => { setCutoff(event.target.value); setMessage(''); }} value={cutoff}>
                <option value="allowed">Exactly 24 hours before original start · allowed</option>
                <option value="late">One minute after cutoff · denied</option>
              </Form.Select>
            </Form.Group>
            <Form.Group controlId="replacement-time">
              <Form.Label>Replacement time</Form.Label>
              <Form.Select
                onChange={(event) => {
                  setScenario(event.target.value);
                  setMessage('');
                }}
                value={scenario}
              >
                <option value="eligible">Mon 11:00–11:30 · same doctor and type</option>
                <option value="lost">Simulate a lost replacement slot</option>
              </Form.Select>
            </Form.Group>
            <p className={styles.boundary}>
              A new slot is not reserved; availability must be rechecked at confirmation.
            </p>
          </>
        ) : (
          <Form.Group controlId="cancel-boundary">
            <Form.Label>Boundary example</Form.Label>
            <Form.Select
              onChange={(event) => {
                setScenario(event.target.value);
                setMessage('');
              }}
              value={scenario}
            >
              <option value="eligible">Exactly 24 hours before original start · allowed</option>
              <option value="late">One minute after cutoff · denied</option>
            </Form.Select>
          </Form.Group>
        )}
        {message && (
          <Alert className={styles.message} variant="warning" role="alert">
            {message}
          </Alert>
        )}
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onHide} variant="secondary">
          Keep appointment
        </Button>
        <Button onClick={confirm} variant={isReschedule ? 'primary' : 'danger'}>
          {isReschedule ? 'Confirm replacement' : 'Confirm cancellation'}
        </Button>
      </Modal.Footer>
    </Modal>
  );
}
