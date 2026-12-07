import OperationalAppointmentList from './OperationalAppointmentList.jsx';
import styles from './ReceptionAppointments.module.css';

export default function ReceptionAppointments() {
  return <div className={styles.page}><OperationalAppointmentList title="Appointments across the clinic" /></div>;
}
