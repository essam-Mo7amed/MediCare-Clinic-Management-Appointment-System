import { useDemo } from '@/app/DemoProvider.jsx';
import { canFinishConsultation, canStartConsultation } from '@/logic/operational.js';
import { Button, Card, EmptyState, StatusBadge } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './Consultations.module.css';

export default function Consultations() {
  const { appointments, visits, updateVisit, updateFollowup } = useDemo();
  const { showToast } = useToast();
  const assigned = visits.map((visit) => ({
    visit,
    appointment: appointments.find((item) => item.ref === visit.appointmentRef),
  })).filter((item) => item.appointment);
  const anotherVisitInProgress = visits.some((visit) => visit.status === 'In consultation');

  function start(visit) {
    if (!canStartConsultation({ status: visit.status, anyVisitInProgress: anotherVisitInProgress })) {
      showToast(anotherVisitInProgress ? 'Another consultation is in progress. Finish it before starting a new one.' : 'A consultation may start only from Checked in.', 'error');
      return;
    }
    updateVisit(visit.appointmentRef, { status: 'In consultation', actualStart: getLocalTime() });
    showToast('Consultation started in the local demo. The appointment time was not changed.', 'success');
  }

  function finish(visit) {
    if (!canFinishConsultation(visit.status)) return;
    updateVisit(visit.appointmentRef, { status: 'Finished', actualEnd: getLocalTime() });
    const appointment = appointments.find((item) => item.ref === visit.appointmentRef);
    if (appointment?.followupRef) updateFollowup(appointment.followupRef, { status: 'Completed' });
    showToast('Visit finished. Clinical notes remain a separate lifecycle and still need explicit finalization.', 'success');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Consultations</p>
        <h2>Care begins when the visit does.</h2>
        <span>Scheduled time, actual arrival, consultation times, and note status stay distinct.</span>
      </section>
      {assigned.length ? (
        <div className={styles.list}>
          {assigned.map(({ appointment, visit }) => (
            <Card className={styles.visit} key={visit.appointmentRef}>
              <div className={styles.title}><div><span>Assigned patient</span><h3>{appointment.patient}</h3></div><StatusBadge status={visit.status} /></div>
              <p>{appointment.doctor} · Scheduled {appointment.start}–{appointment.end}</p>
              <div className={styles.times}>
                <span><strong>Actual arrival</strong>{visit.actualArrival ?? 'Not recorded'}</span>
                <span><strong>Actual consultation</strong>{visit.actualStart ?? 'Not started'}{visit.actualEnd ? `–${visit.actualEnd}` : ''}</span>
              </div>
              {visit.status === 'Checked in' && <Button disabled={anotherVisitInProgress} onClick={() => start(visit)} variant="primary">Start consultation</Button>}
              {visit.status === 'In consultation' && <Button onClick={() => finish(visit)} variant="primary">Finish visit</Button>}
              {visit.status === 'Finished' && <p className={styles.noteState}>The visit is finished. Note finalization remains separate.</p>}
            </Card>
          ))}
        </div>
      ) : (
        <EmptyState description="A visit appears after an assigned patient has checked in." title="No assigned consultations" />
      )}
    </div>
  );
}

function getLocalTime() {
  return new Intl.DateTimeFormat('en-GB', {
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).format(new Date());
}
