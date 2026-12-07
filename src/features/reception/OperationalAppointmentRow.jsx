import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import styles from './OperationalAppointmentRow.module.css';

export default function OperationalAppointmentRow({ appointment, onAttendance, onCancel, onCheckIn, showAttendance = false, showCheckIn = false, showCancel = false }) {
  return (
    <Card className={styles.row}>
      <div className={styles.time}>
        <strong>{appointment.start}</strong>
        <span>Scheduled</span>
      </div>
      <div className={styles.identity}>
        <div className={styles.title}><h3>{appointment.patient}</h3><StatusBadge status={appointment.status} /></div>
        <p>{appointment.doctor} · {appointment.type}</p>
        <span>Scheduled fee {appointment.fee} EGP · not evidence of payment</span>
      </div>
      <div className={styles.actions}>
        {showCheckIn && appointment.status === 'Confirmed' && <Button onClick={() => onCheckIn(appointment)} variant="primary">Check in</Button>}
        {showAttendance && (appointment.status === 'Checked in' || appointment.status === 'Confirmed') && <Button onClick={() => onAttendance(appointment)} variant="secondary">Record attendance</Button>}
        {showCancel && appointment.status === 'Confirmed' && <Button onClick={() => onCancel(appointment)} variant="quiet">Cancel</Button>}
      </div>
    </Card>
  );
}
