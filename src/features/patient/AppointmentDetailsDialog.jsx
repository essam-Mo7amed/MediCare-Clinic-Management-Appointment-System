import { Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { StatusBadge } from '@/components/ui/index.js';
import styles from './AppointmentDetailsDialog.module.css';

export default function AppointmentDetailsDialog({ appointment, onHide }) {
  const { visits } = useDemo();
  const visit = visits.find((item) => item.appointmentRef === appointment?.ref);

  return (
    <Modal
      aria-describedby="appointment-details-description"
      aria-labelledby="appointment-details-title"
      centered
      onHide={onHide}
      show={Boolean(appointment)}
    >
      <Modal.Header closeButton>
        <Modal.Title id="appointment-details-title">Appointment details</Modal.Title>
      </Modal.Header>
      <Modal.Body>
        <p id="appointment-details-description">
          Operational details only. Clinical notes and draft records are not shown here.
        </p>
        {appointment && (
          <>
            <div className={styles.status}>
              <span>Appointment</span>
              <StatusBadge status={appointment.status} />
            </div>
            <dl className={styles.details}>
              <div><dt>Doctor</dt><dd>{appointment.doctor}</dd></div>
              <div><dt>Visit type</dt><dd>{appointment.type}</dd></div>
              <div><dt>Scheduled time</dt><dd>{appointment.start}–{appointment.end}</dd></div>
              <div><dt>Saved scheduled fee</dt><dd>{appointment.fee} EGP · not a payment</dd></div>
              <div><dt>Visit status</dt><dd><StatusBadge status={visit?.status ?? 'Not started'} /></dd></div>
              <div><dt>Actual arrival</dt><dd>{visit?.actualArrival ?? 'Not recorded'}</dd></div>
              <div><dt>Actual consultation</dt><dd>{visit?.actualStart ? `${visit.actualStart}${visit.actualEnd ? `–${visit.actualEnd}` : ''}` : 'Not started'}</dd></div>
            </dl>
            <p className={styles.note}>Appointment, visit, and clinical-record states are separate. This interface stores no persistent history.</p>
          </>
        )}
      </Modal.Body>
    </Modal>
  );
}
