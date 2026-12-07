import { useEffect, useRef } from 'react';
import { Alert, Modal } from 'react-bootstrap';
import { CheckCircle2 } from 'lucide-react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { useBookingFlow } from '@/hooks/useBookingFlow.js';
import { hasDemoScheduleConflict, isBookingSlotEligible } from '@/logic/booking.js';
import { Stepper } from '@/components/ui/index.js';
import BookingStepDetails from './BookingStepDetails.jsx';
import BookingStepDoctor from './BookingStepDoctor.jsx';
import BookingStepReview from './BookingStepReview.jsx';
import BookingDialogActions from './BookingDialogActions.jsx';
import styles from './BookingDialog.module.css';

const steps = ['Doctor and time', 'Details and terms', 'Review and confirm'];

export default function BookingDialog({
  followupRecommendation = null,
  patientName = '',
  show,
  doctor: initialDoctor,
  slot: initialSlot,
  onHide,
}) {
  const flow = useBookingFlow();
  const { reset, updateField } = flow;
  const { role, data, appointments, addAppointment, updateFollowup } = useDemo();
  const firstField = useRef(null);
  const previousShow = useRef(false);
  const submitLock = useRef(false);
  const doctor =
    data.doctors.find((item) => item.name === flow.values.doctor) ??
    initialDoctor ??
    data.doctors[0];
  const isFollowup = Boolean(followupRecommendation);
  const duration = isFollowup ? followupRecommendation.durationMinutes : flow.values.type === 'Follow-up' ? 15 : 30;
  const fee = isFollowup ? followupRecommendation.fee : flow.values.type === 'Follow-up' ? doctor?.followupFee : doctor?.fee;
  const isStaff = role.id !== 'patient';

  useEffect(() => {
    if (show && !previousShow.current) {
      submitLock.current = false;
      reset();
      updateField('doctor', followupRecommendation?.doctor ?? initialDoctor?.name ?? data.doctors[0].name);
      updateField('slot', initialSlot || data.doctors.find((item) => item.name === (followupRecommendation?.doctor ?? initialDoctor?.name))?.slots[0] || data.doctors[0].slots[0]);
      updateField('type', isFollowup ? 'Follow-up' : 'Consultation');
      updateField('patient', followupRecommendation?.patient ?? (patientName || (role.id === 'patient' ? 'Mariam Hassan' : '')));
    }
    previousShow.current = show;
  }, [data.doctors, followupRecommendation, initialDoctor, initialSlot, isFollowup, patientName, reset, role.id, show, updateField]);

  function advance() {
    if (flow.blocked) return;
    if (flow.step === 0 && (!flow.values.doctor || !flow.values.slot)) {
      flow.showConflict('Choose a doctor and an example time to continue.');
      return;
    }
    if (
      flow.step === 1 &&
      (!flow.values.termsAccepted || (isStaff && !flow.values.patient.trim()))
    ) {
      flow.showConflict('Complete the required details and review the current terms first.');
      return;
    }
    flow.setStep(flow.step + 1);
  }

  function confirm() {
    if (submitLock.current || flow.result) return;
    if (isFollowup && (!followupRecommendation || doctor?.name !== followupRecommendation.doctor || flow.values.type !== 'Follow-up')) {
      flow.showConflict('This follow-up must stay with its author, patient, and doctor. No booking was created.');
      return;
    }
    if (
      !isBookingSlotEligible({
        now: '2026-12-01T10:30:00.000Z',
        start: boundaryStart(flow.values.boundary),
        durationMinutes: duration,
      })
    ) {
      flow.showConflict(
        flow.values.boundary === 'early'
          ? 'Rejected: minimum notice is 2 hours, inclusive. No booking was created.'
          : 'Rejected: maximum horizon is 30 rolling days, inclusive. No booking was created.',
      );
      return;
    }
    if (flow.blocked) return;
    if (!flow.values.termsAccepted || !doctor?.fee) {
      flow.setStep(1);
      flow.showConflict('Review and accept the current fee and terms before confirming.');
      return;
    }
    const patient = followupRecommendation?.patient ?? (isStaff ? flow.values.patient.trim() : 'Mariam Hassan');
    const start = flow.values.slot;
    const end = getEndTime(start, duration);
    if (hasDemoScheduleConflict({ patient, doctor: doctor.name, start, end }, appointments)) {
      flow.showConflict('Conflict: this doctor or patient already has an overlapping appointment. Choose another published time; no booking was created.');
      return;
    }
    submitLock.current = true;
    const appointment = {
      ref: `DEMO-${String(Date.now()).slice(-5)}`,
      patient,
      doctor: doctor.name,
      type: flow.values.type,
      start,
      end,
      status: 'Confirmed',
      fee,
      ...(followupRecommendation ? { followupRef: followupRecommendation.ref } : {}),
    };
    addAppointment(appointment);
    if (followupRecommendation) updateFollowup(followupRecommendation.ref, { status: 'Booked', bookingRef: appointment.ref });
    flow.confirm({ ...appointment, slot: appointment.start, duration });
  }

  return (
    <Modal
      aria-describedby="booking-description"
      aria-labelledby="booking-title"
      centered
      contentClassName={styles.modal}
      dialogClassName={styles.dialog}
      onEntered={() => firstField.current?.focus()}
      onHide={onHide}
      scrollable
      show={show}
      size="lg"
    >
      <Modal.Header className={styles.header} closeButton>
        <div>
          <span className={styles.kicker}>Appointment booking</span>
          <Modal.Title id="booking-title">Book a visit</Modal.Title>
        </div>
      </Modal.Header>
      <Modal.Body className={styles.body}>
        <p className={styles.description} id="booking-description">
          This local flow simulates confirmation. A shown slot is not a reservation.
        </p>
        <Stepper activeStep={flow.step} steps={steps} title="Booking steps" />
        {flow.message && (
          <Alert className={styles.alert} variant="warning">
            {flow.message}
          </Alert>
        )}
        {flow.result && (
          <Alert className={styles.success} variant="success">
            <CheckCircle2 aria-hidden="true" size={19} />
            <span>
              Simulated confirmation: {flow.result.doctor}, {flow.result.slot} ·{' '}
              {flow.result.duration} min · {flow.result.fee} EGP. No real appointment was saved.
            </span>
          </Alert>
        )}
        {flow.step === 0 && (
          <BookingStepDoctor
            doctors={data.doctors}
            firstField={firstField}
            followupDoctor={isFollowup && role.id === 'patient' ? followupRecommendation.doctor : undefined}
            followupEligible={isFollowup && role.id === 'patient'}
            onChange={flow.updateField}
            values={flow.values}
          />
        )}
        {flow.step === 1 && (
          <BookingStepDetails
            doctor={doctor}
            duration={duration}
            fee={fee}
            isStaff={isStaff}
            onChange={flow.updateField}
            values={flow.values}
          />
        )}
        {flow.step === 2 && (
          <BookingStepReview
            doctor={doctor}
            duration={duration}
            fee={fee}
            isStaff={isStaff}
            values={flow.values}
          />
        )}
      </Modal.Body>
      <Modal.Footer className={styles.footer}>
        <BookingDialogActions flow={flow} onConfirm={confirm} onContinue={advance} />
      </Modal.Footer>
    </Modal>
  );
}

function getEndTime(slot, durationMinutes) {
  const [hours, minutes] = slot.split(' ').at(-1).split(':').map(Number);
  const endMinutes = hours * 60 + minutes + durationMinutes;
  return `${String(Math.floor(endMinutes / 60) % 24).padStart(2, '0')}:${String(endMinutes % 60).padStart(2, '0')}`;
}

function boundaryStart(boundary) {
  const starts = {
    standard: '2026-12-01T12:30:00.000Z',
    early: '2026-12-01T11:00:00.000Z',
    minimum: '2026-12-01T12:30:00.000Z',
    horizon: '2026-12-31T10:30:00.000Z',
    beyond: '2026-12-31T10:35:00.000Z',
  };
  return starts[boundary] ?? starts.standard;
}
