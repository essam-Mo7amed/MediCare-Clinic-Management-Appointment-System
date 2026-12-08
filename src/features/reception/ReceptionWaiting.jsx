import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useDemo } from '@/app/DemoProvider.jsx';
import { EmptyState } from '@/components/ui/index.js';
import AttendanceDialog from './AttendanceDialog.jsx';
import OperationalAppointmentRow from './OperationalAppointmentRow.jsx';
import styles from './ReceptionWaiting.module.css';

export default function ReceptionWaiting() {
  const { appointments, role } = useDemo();
  const [selected, setSelected] = useState(null);
  const queue = useMemo(
    () => appointments.filter((item) => item.status === 'Checked in').sort((first, second) => scheduledMinute(first.start) - scheduledMinute(second.start)),
    [appointments],
  );

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Waiting list</p>
        <h2>Scheduled time sets the queue.</h2>
        <span>Early arrivals do not move ahead. Late arrivals are coordination flags, not automatic denial.</span>
      </section>
      {queue.length ? (
        <div className={styles.queue}>
          {queue.map((item) => <OperationalAppointmentRow appointment={item} key={item.ref} onAttendance={setSelected} showAttendance />)}
        </div>
      ) : (
        <EmptyState description="Check in an eligible appointment to add it to the clinic queue." title="No one is waiting" />
      )}
      <div className={styles.note}>
        <p>Actual arrival time is recorded separately from scheduled start. No-show is manual after scheduled end; no timer changes attendance automatically.</p>
        <Link className={styles.returnLink} to={`/workspace/${role.id}/desk`}>Return to clinic desk</Link>
      </div>
      <AttendanceDialog appointment={selected} onHide={() => setSelected(null)} />
    </div>
  );
}

function scheduledMinute(value) {
  const [hours, minutes] = value.split(' ').at(-1).split(':').map(Number);
  return hours * 60 + minutes;
}
