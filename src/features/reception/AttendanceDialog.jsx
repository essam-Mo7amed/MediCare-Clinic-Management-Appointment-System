import { useState } from 'react';
import { Alert, Form, Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { canRecordNoShow } from '@/logic/operational.js';
import { Button } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './AttendanceDialog.module.css';

export default function AttendanceDialog({ appointment, onHide }) {
  const [outcome, setOutcome] = useState('Arrived but not seen');
  const [endScenario, setEndScenario] = useState('after');
  const [reason, setReason] = useState('');
  const [message, setMessage] = useState('');
  const { data, visits, updateAppointment } = useDemo();
  const { showToast } = useToast();
  const visit = visits.find((item) => item.appointmentRef === appointment?.ref);

  function confirm() {
    if (outcome === 'No-show') {
      const valid = canRecordNoShow({
        now: endScenario === 'before' ? data.bookingExamples.attendance.beforeEnd : data.bookingExamples.attendance.afterEnd,
        scheduledEnd: data.bookingExamples.attendance.scheduledEnd,
        arrivalRecorded: Boolean(visit?.actualArrival) || appointment.status === 'Checked in',
        visitStarted: visit?.status === 'In consultation',
        clinicCancelled: appointment.status === 'Cancelled',
      });
      if (!valid) {
        setMessage('Verify the scheduled end and confirm no arrival, consultation, or clinic cancellation before recording No-show.');
        return;
      }
      if (!reason.trim()) {
        setMessage('Add a verification reason before recording No-show.');
        return;
      }
    }
    updateAppointment(appointment.ref, { status: outcome });
    onHide();
    showToast(`${outcome} recorded in local demo only. No visit or backend record was changed.`, 'success');
  }

  return (
    <Modal aria-describedby="attendance-description" aria-labelledby="attendance-title" centered onHide={onHide} show={Boolean(appointment)}>
      <Modal.Header closeButton><Modal.Title id="attendance-title">Record attendance outcome</Modal.Title></Modal.Header>
      <Modal.Body>
        <p id="attendance-description">No-show is a manual outcome only after scheduled end and after verifying no arrival, consultation, or clinic cancellation. No automatic timer runs.</p>
        <div className={styles.summary}><strong>{appointment?.patient}</strong><span>Scheduled {appointment?.start} · Visit status {visit?.status ?? 'Not started'}</span></div>
        <Form.Group controlId="attendance-outcome">
          <Form.Label>Outcome</Form.Label>
          <Form.Select onChange={(event) => { setOutcome(event.target.value); setMessage(''); }} value={outcome}>
            <option>Arrived but not seen</option>
            <option>No-show</option>
          </Form.Select>
        </Form.Group>
        {outcome === 'No-show' && <Form.Group className="mt-3" controlId="attendance-end-boundary"><Form.Label>Scheduled end check</Form.Label><Form.Select onChange={(event) => { setEndScenario(event.target.value); setMessage(''); }} value={endScenario}><option value="after">After scheduled end · verify no arrival</option><option value="before">Before scheduled end · reject</option></Form.Select></Form.Group>}
        <Form.Group className="mt-3" controlId="attendance-reason">
          <Form.Label>Verification or correction reason</Form.Label>
          <Form.Control onChange={(event) => { setReason(event.target.value); setMessage(''); }} rows={2} as="textarea" value={reason} />
        </Form.Group>
        {message && <Alert className={styles.message} role="alert" variant="warning">{message}</Alert>}
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onHide} variant="secondary">Back</Button>
        <Button onClick={confirm} variant="primary">Record outcome</Button>
      </Modal.Footer>
    </Modal>
  );
}
