import { useState } from 'react';
import { CalendarDays, Clock3 } from 'lucide-react';
import { Button, Card, EmptyState, StatusBadge } from '@/components/ui/index.js';
import { useDemo } from '@/app/DemoProvider.jsx';
import AppointmentActionDialog from './AppointmentActionDialog.jsx';
import AppointmentDetailsDialog from './AppointmentDetailsDialog.jsx';
import styles from './PatientAppointments.module.css';

export default function PatientAppointments({ onBook }) {
  const { appointments } = useDemo();
  const [selected, setSelected] = useState(null);
  const [detailsAppointment, setDetailsAppointment] = useState(null);
  const [action, setAction] = useState(null);

  function openAction(item, nextAction) {
    setSelected(item);
    setAction(nextAction);
  }

  function closeAction() {
    setAction(null);
    setSelected(null);
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Appointments</p>
        <h2>Every visit, clearly laid out.</h2>
        <span>
          Scheduled times and saved fees are shown separately from attendance and payments.
        </span>
      </section>
      {appointments.length ? (
        <div className={styles.list}>
          {appointments.map((item) => {
            const canChange = item.status === 'Confirmed';
            return (
              <Card className={styles.item} key={item.ref}>
                <div className={styles.dateIcon}>
                  <CalendarDays aria-hidden="true" size={21} />
                </div>
                <div className={styles.details}>
                  <div className={styles.titleRow}>
                    <h3>{item.doctor}</h3>
                    <StatusBadge status={item.status} />
                  </div>
                  <p>
                    {item.type} · {item.start}–{item.end}
                  </p>
                  <span>
                    <Clock3 aria-hidden="true" size={14} /> Scheduled fee {item.fee} EGP · not
                    evidence of payment
                  </span>
                </div>
                <div className={styles.actions}>
                  <Button onClick={() => setDetailsAppointment(item)} variant="quiet">
                    View details
                  </Button>
                  {canChange && (
                    <Button onClick={() => openAction(item, 'reschedule')} variant="secondary">
                      Reschedule
                    </Button>
                  )}
                  {canChange && (
                    <Button onClick={() => openAction(item, 'cancel')} variant="quiet">
                      Cancel
                    </Button>
                  )}
                </div>
              </Card>
            );
          })}
        </div>
      ) : (
        <EmptyState
          action={
            <Button onClick={onBook} variant="primary">
              Book a visit
            </Button>
          }
          description="Browse doctors and example times to plan a visit."
          title="No appointments yet"
        />
      )}
      <AppointmentActionDialog action={action} appointment={selected} onHide={closeAction} />
      <AppointmentDetailsDialog appointment={detailsAppointment} onHide={() => setDetailsAppointment(null)} />
    </div>
  );
}
