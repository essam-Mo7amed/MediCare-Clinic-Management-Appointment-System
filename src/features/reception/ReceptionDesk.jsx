import { useState } from 'react';
import { ArrowRight, Clock3 } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Card, MetricTile } from '@/components/ui/index.js';
import CheckInDialog from './CheckInDialog.jsx';
import OperationalAppointmentRow from './OperationalAppointmentRow.jsx';
import StaffCancellationDialog from './StaffCancellationDialog.jsx';
import styles from './ReceptionDesk.module.css';

export default function ReceptionDesk() {
  const { appointments, contacts } = useDemo();
  const [selected, setSelected] = useState(null);
  const [cancelTarget, setCancelTarget] = useState(null);
  const checkedInCount = appointments.filter((item) => item.status === 'Checked in').length;

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Reception desk</p>
        <h2>Keep today moving, one clear step at a time.</h2>
        <span>Operational details only. Clinical notes and private visit content are not shown.</span>
      </section>
      <div className={styles.metrics}>
        <MetricTile detail="Clinic-wide synthetic list" label="Appointments today" value={appointments.length} />
        <MetricTile detail="Ordered by scheduled time" label="Checked in" value={checkedInCount} />
        <MetricTile detail="Needs patient agreement" label="Contact work" value={contacts.filter((item) => item.status !== 'Completed').length} />
      </div>
      <Card className={styles.feature} title="Clinic agenda">
        <p className={styles.featureNote}><Clock3 aria-hidden="true" size={16} /> Scheduled time and actual arrival are separate.</p>
        <div className={styles.rows}>
          {appointments.map((item) => <OperationalAppointmentRow appointment={item} key={item.ref} onCancel={setCancelTarget} onCheckIn={setSelected} showCancel showCheckIn />)}
        </div>
      </Card>
      <Link className={styles.waitingLink} to="/workspace/receptionist/waiting">Open waiting list <ArrowRight aria-hidden="true" size={17} /></Link>
      <Link className={styles.registerLink} to="/workspace/receptionist/registration">Register a patient <ArrowRight aria-hidden="true" size={17} /></Link>
      <CheckInDialog appointment={selected} onHide={() => setSelected(null)} />
      <StaffCancellationDialog appointment={cancelTarget} onHide={() => setCancelTarget(null)} />
    </div>
  );
}
