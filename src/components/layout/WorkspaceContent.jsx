import { Button, Card } from '@/components/ui/index.js';
import AuthScreen from '@/features/auth/AuthScreen.jsx';
import DoctorDirectory from '@/features/patient/DoctorDirectory.jsx';
import PatientAppointments from '@/features/patient/PatientAppointments.jsx';
import PatientHome from '@/features/patient/PatientHome.jsx';
import PatientInbox from '@/features/patient/PatientInbox.jsx';
import PatientProfile from '@/features/patient/PatientProfile.jsx';
import PatientRecords from '@/features/patient/PatientRecords.jsx';
import styles from './WorkspaceContent.module.css';

export default function WorkspaceContent({ onBook, onChooseDoctor, page, role }) {
  if (role.id === 'patient') {
    if (page.id === 'home') return <PatientHome onBook={onBook} />;
    if (page.id === 'access') return <AuthScreen />;
    if (page.id === 'directory') return <DoctorDirectory onChooseDoctor={onChooseDoctor} />;
    if (page.id === 'appointments') return <PatientAppointments onBook={onBook} />;
    if (page.id === 'records') return <PatientRecords />;
    if (page.id === 'inbox') return <PatientInbox />;
    if (page.id === 'profile') return <PatientProfile />;
  }

  return (
    <section aria-labelledby="workspace-welcome" className={styles.placeholder}>
      <p className={styles.role}>{role.label}</p>
      <h2 id="workspace-welcome">Your next step starts here.</h2>
      <p>{role.description}</p>
      <Card className={styles.feature}>
        <span>Current section</span>
        <strong>{page.label}</strong>
        <p>Use your role navigation to move through the clinic workspace.</p>
        <Button onClick={onBook} variant="primary">
          Book a visit
        </Button>
      </Card>
    </section>
  );
}
