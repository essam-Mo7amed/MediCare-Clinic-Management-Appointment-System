import { useState } from 'react';
import { Alert, Form, Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button } from '@/components/ui/index.js';
import FormField from '@/components/ui/FormField.jsx';
import { useToast } from '@/hooks/useToast.js';
import styles from './StaffCancellationDialog.module.css';

export default function StaffCancellationDialog({ appointment, onHide }) {
  const [scenario, setScenario] = useState('before-start');
  const [reason, setReason] = useState('');
  const [message, setMessage] = useState('');
  const { visits, updateAppointment, addContact } = useDemo();
  const { showToast } = useToast();
  const visit = visits.find((item) => item.appointmentRef === appointment?.ref);
  const late = scenario === 'late-assisted';

  function confirm() {
    if (appointment.status !== 'Confirmed' || visit?.status === 'In consultation' || visit?.status === 'Finished') {
      setMessage('An arrived, in-progress, or closed visit cannot be cancelled through this ordinary action. No change was made.');
      return;
    }
    if (scenario === 'started') {
      setMessage('Consultation has started. This appointment cannot be cancelled through the ordinary flow.');
      return;
    }
    if (late && !reason.trim()) {
      setMessage('A reason is required for late staff-assisted cancellation.');
      return;
    }
    updateAppointment(appointment.ref, {
      status: 'Cancelled',
      cancellationCause: late ? 'Clinic initiated · late assisted' : 'Clinic initiated',
      cancellationReason: reason.trim(),
    });
    addContact({
      patient: appointment.patient,
      original: `${appointment.ref} · clinic cancellation`,
      status: 'Awaiting contact',
      attempts: 'No attempts recorded',
    });
    onHide();
    showToast('Clinic cancellation is simulated. Contact work remains open until patient agreement is represented.', 'success');
  }

  return (
    <Modal aria-describedby="staff-cancel-description" aria-labelledby="staff-cancel-title" centered onHide={onHide} show={Boolean(appointment)}>
      <Modal.Header closeButton><Modal.Title id="staff-cancel-title">Clinic cancellation</Modal.Title></Modal.Header>
      <Modal.Body>
        <p id="staff-cancel-description">A clinic-initiated cancellation creates contact work. Non-response is not agreement and does not create a No-show.</p>
        <div className={styles.summary}><strong>{appointment?.patient}</strong><span>{appointment?.doctor} · {appointment?.start} · saved fee {appointment?.fee} EGP</span></div>
        <Form.Group controlId="staff-cancel-scenario">
          <Form.Label>Cancellation scenario</Form.Label>
          <Form.Select onChange={(event) => { setScenario(event.target.value); setMessage(''); }} value={scenario}>
            <option value="before-start">Before consultation starts</option>
            <option value="late-assisted">Late staff-assisted cancellation · reason required</option>
            <option value="started">Consultation already started · reject</option>
          </Form.Select>
        </Form.Group>
        {late && <FormField error={message.includes('reason') ? message : ''} id="staff-cancel-reason" label="Reason" required><Form.Control onChange={(event) => { setReason(event.target.value); setMessage(''); }} rows={3} as="textarea" value={reason} /></FormField>}
        {message && <Alert className={styles.message} role="alert" variant="warning">{message}</Alert>}
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onHide} variant="secondary">Keep appointment</Button>
        <Button onClick={confirm} variant="danger">Confirm clinic cancellation</Button>
      </Modal.Footer>
    </Modal>
  );
}
