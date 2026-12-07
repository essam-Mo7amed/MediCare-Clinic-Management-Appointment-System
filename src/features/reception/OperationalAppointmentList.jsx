import { useState } from 'react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { EmptyState } from '@/components/ui/index.js';
import AttendanceDialog from './AttendanceDialog.jsx';
import CheckInDialog from './CheckInDialog.jsx';
import StaffCancellationDialog from './StaffCancellationDialog.jsx';
import OperationalAppointmentRow from './OperationalAppointmentRow.jsx';
import styles from './OperationalAppointmentList.module.css';

export default function OperationalAppointmentList({ title }) {
  const { appointments } = useDemo();
  const [checkInTarget, setCheckInTarget] = useState(null);
  const [attendanceTarget, setAttendanceTarget] = useState(null);
  const [cancelTarget, setCancelTarget] = useState(null);

  return (
    <div className={styles.listPage}>
      <section className={styles.intro}>
        <p>Clinic operations</p>
        <h2>{title}</h2>
        <span>Operational identity and appointment status only. Clinical details are not shown.</span>
      </section>
      {appointments.length ? (
        <div className={styles.rows}>
          {appointments.map((item) => (
            <OperationalAppointmentRow
              appointment={item}
              key={item.ref}
              onAttendance={setAttendanceTarget}
              onCancel={setCancelTarget}
              onCheckIn={setCheckInTarget}
              showAttendance
              showCancel
              showCheckIn
            />
          ))}
        </div>
      ) : (
        <EmptyState description="Confirmed appointments appear here after they are simulated." title="No appointments to show" />
      )}
      <CheckInDialog appointment={checkInTarget} onHide={() => setCheckInTarget(null)} />
      <AttendanceDialog appointment={attendanceTarget} onHide={() => setAttendanceTarget(null)} />
      <StaffCancellationDialog appointment={cancelTarget} onHide={() => setCancelTarget(null)} />
    </div>
  );
}
