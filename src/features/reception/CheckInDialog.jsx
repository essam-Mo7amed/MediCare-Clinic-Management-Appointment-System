import { useState } from 'react';
import { Alert, Form, Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { canCheckIn } from '@/logic/operational.js';
import { Button } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './CheckInDialog.module.css';

export default function CheckInDialog({ appointment, onHide }) {
  const [scenario, setScenario] = useState('on-date');
  const [arrivalTime, setArrivalTime] = useState('10:24');
  const [message, setMessage] = useState('');
  const { data, updateAppointment, updateVisit } = useDemo();
  const { showToast } = useToast();

  function confirm() {
    const allowed = canCheckIn({
      status: scenario === 'closed' ? 'Cancelled' : appointment.status,
      appointmentLocalDate: scenario === 'early' ? data.bookingExamples.checkIn.earlyAppointmentDate : data.bookingExamples.checkIn.clinicLocalDate,
      clinicLocalDate: data.bookingExamples.checkIn.clinicLocalDate,
    });
    if (!allowed) {
      setMessage(scenario === 'early'
        ? 'Check-in is not allowed before the clinic-local appointment date. No change was made.'
        : 'Only an eligible Confirmed appointment can be checked in. No change was made.');
      return;
    }
    updateAppointment(appointment.ref, { status: 'Checked in' });
    updateVisit(appointment.ref, { status: 'Checked in', scheduledStart: appointment.start, actualArrival: arrivalTime, actualStart: null, actualEnd: null });
    onHide();
    showToast(`Check-in simulated at ${arrivalTime}. Scheduled time is unchanged; nothing was saved to a backend.`, 'success');
  }

  return (
    <Modal aria-describedby="checkin-description" aria-labelledby="checkin-title" centered onHide={onHide} show={Boolean(appointment)}>
      <Modal.Header closeButton><Modal.Title id="checkin-title">Check in patient</Modal.Title></Modal.Header>
      <Modal.Body>
        <p id="checkin-description">Check-in is limited to a Confirmed appointment on its clinic-local appointment date. Actual arrival is separate from scheduled time.</p>
        <div className={styles.summary}><strong>{appointment?.patient}</strong><span>{appointment?.doctor} · {appointment?.start}</span></div>
        <Form.Group controlId="checkin-scenario">
          <Form.Label>Arrival scenario</Form.Label>
          <Form.Select onChange={(event) => { setScenario(event.target.value); setMessage(''); }} value={scenario}>
            <option value="on-date">Appointment date · eligible</option>
            <option value="early">Before appointment date · reject</option>
            <option value="closed">Cancelled or closed appointment · reject</option>
          </Form.Select>
        </Form.Group>
        <Form.Group className="mt-3" controlId="checkin-arrival">
          <Form.Label>Actual arrival time</Form.Label>
          <Form.Control onChange={(event) => setArrivalTime(event.target.value)} required type="time" value={arrivalTime} />
        </Form.Group>
        {message && <Alert className={styles.message} role="alert" variant="warning">{message}</Alert>}
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onHide} variant="secondary">Back</Button>
        <Button onClick={confirm} variant="primary">Record check-in</Button>
      </Modal.Footer>
    </Modal>
  );
}
