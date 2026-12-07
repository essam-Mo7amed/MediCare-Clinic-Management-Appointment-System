import { useMemo } from 'react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button, Card, EmptyState, StatusBadge } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './DoctorFollowup.module.css';

export default function DoctorFollowup() {
  const { data, visits, appointments, followups, addFollowup } = useDemo();
  const { showToast } = useToast();
  const completedVisit = useMemo(() => visits.find((visit) => visit.status === 'Finished'), [visits]);
  const sourceAppointment = appointments.find((item) => item.ref === completedVisit?.appointmentRef);
  const recommendation = followups.find((item) => item.appointmentRef === sourceAppointment?.ref && ['Available', 'Booked'].includes(item.status));

  function createRecommendation() {
    if (!completedVisit || !sourceAppointment || recommendation) return;
    addFollowup({
      ref: `FOLLOWUP-${Date.now().toString().slice(-5)}`,
      appointmentRef: sourceAppointment.ref,
      patient: sourceAppointment.patient,
      doctor: sourceAppointment.doctor,
      type: 'Follow-up',
      durationMinutes: Number(data.settings.followupDurationMinutes),
      fee: data.doctors.find((item) => item.name === sourceAppointment.doctor)?.followupFee ?? 0,
      status: 'Available',
    });
    showToast('Follow-up recommendation created for the same patient and doctor. No appointment was booked.', 'success');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Follow-up</p>
        <h2>Offer the next step only when it is yours to offer.</h2>
        <span>A recommendation stays bound to its author, patient, doctor, and visit type.</span>
      </section>
      {recommendation ? (
        <Card className={styles.feature} title="Author-bound recommendation">
          <StatusBadge status={recommendation.status === 'Available' ? 'Released' : recommendation.status} />
          <h3>{recommendation.patient} · {recommendation.doctor}</h3>
          <p>Follow-up · {recommendation.durationMinutes} min · {recommendation.fee} EGP example</p>
          <p>One active booking is allowed. Completion consumes it; cancellation, No-show, or Arrived but not seen releases it for the same doctor.</p>
        </Card>
      ) : completedVisit && sourceAppointment ? (
        <Card className={styles.feature} title="Completed visit">
          <p>{sourceAppointment.patient} · {sourceAppointment.doctor}</p>
          <p>The visit is finished. Creating a recommendation is a separate action; it does not book an appointment.</p>
          <Button onClick={createRecommendation} variant="primary">Create follow-up recommendation</Button>
        </Card>
      ) : (
        <EmptyState description="Finish an assigned consultation before making a patient follow-up offer." title="No completed visit to follow up" />
      )}
      <Card className={styles.fit} title="Example slot fit">
        <p>15-minute follow-up may fit a free 09:30–09:45 interval. A 30-minute consultation does not.</p>
        <p>Availability remains illustrative and must be rechecked when the patient books.</p>
      </Card>
    </div>
  );
}
