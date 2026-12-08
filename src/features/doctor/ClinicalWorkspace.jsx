import { useDemo } from '@/app/DemoProvider.jsx';
import { Link } from 'react-router-dom';
import { EmptyState } from '@/components/ui/index.js';
import ClinicalDocuments from './ClinicalDocuments.jsx';
import ClinicalNoteEditor from './ClinicalNoteEditor.jsx';
import PrescriptionEditor from './PrescriptionEditor.jsx';
import styles from './ClinicalWorkspace.module.css';

export default function ClinicalWorkspace() {
  const { visits, appointments } = useDemo();
  const assignedVisits = visits.map((visit) => ({
    visit,
    appointment: appointments.find((item) => item.ref === visit.appointmentRef),
  })).filter((item) => item.appointment);
  const activeVisit = assignedVisits.find(({ visit }) => visit.status === 'In consultation' || visit.status === 'Finished');

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Clinical workspace</p>
        <h2>Author your clinical record with care.</h2>
        <span>Drafts remain author-only. Visit completion and note finalization are separate decisions.</span>
      </section>
      {activeVisit ? (
        <>
          <div className={styles.patientBar}>
            <div><span>Assigned patient</span><strong>{activeVisit.appointment.patient}</strong></div>
            <div><span>Visit status</span><strong>{activeVisit.visit.status}</strong></div>
            <div><span>Scheduled</span><strong>{activeVisit.appointment.start}–{activeVisit.appointment.end}</strong></div>
          </div>
          <ClinicalNoteEditor visit={activeVisit.visit} />
          <PrescriptionEditor />
          <ClinicalDocuments />
        </>
      ) : (
        <EmptyState description="Start an assigned consultation from the checked-in visit before creating an author-only draft." title="No active consultation" action={<Link className={styles.link} to="/workspace/doctor/consultations">Open consultations</Link>} />
      )}
    </div>
  );
}
