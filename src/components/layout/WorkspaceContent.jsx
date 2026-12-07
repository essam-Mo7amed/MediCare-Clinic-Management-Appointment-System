import { Button, Card } from '@/components/ui/index.js';
import AuthScreen from '@/features/auth/AuthScreen.jsx';
import DoctorDirectory from '@/features/patient/DoctorDirectory.jsx';
import PatientAppointments from '@/features/patient/PatientAppointments.jsx';
import PatientHome from '@/features/patient/PatientHome.jsx';
import PatientInbox from '@/features/patient/PatientInbox.jsx';
import PatientProfile from '@/features/patient/PatientProfile.jsx';
import PatientRecords from '@/features/patient/PatientRecords.jsx';
import ReceptionDesk from '@/features/reception/ReceptionDesk.jsx';
import ReceptionRegistration from '@/features/reception/ReceptionRegistration.jsx';
import ReceptionAppointments from '@/features/reception/ReceptionAppointments.jsx';
import ReceptionWaiting from '@/features/reception/ReceptionWaiting.jsx';
import ContactWork from '@/features/reception/ContactWork.jsx';
import ReceptionCollections from '@/features/reception/ReceptionCollections.jsx';
import OperationalAppointmentList from '@/features/reception/OperationalAppointmentList.jsx';
import DoctorSchedule from '@/features/doctor/DoctorSchedule.jsx';
import Consultations from '@/features/doctor/Consultations.jsx';
import ClinicalWorkspace from '@/features/doctor/ClinicalWorkspace.jsx';
import DoctorFollowup from '@/features/doctor/DoctorFollowup.jsx';
import ManagerOverview from '@/features/manager/ManagerOverview.jsx';
import ManagerSchedule from '@/features/manager/ManagerSchedule.jsx';
import ManagerFinance from '@/features/manager/ManagerFinance.jsx';
import ManagerReports from '@/features/manager/ManagerReports.jsx';
import ManagerSettings from '@/features/manager/ManagerSettings.jsx';
import styles from './WorkspaceContent.module.css';

export default function WorkspaceContent({ onBook, onBookFollowup, onChooseDoctor, page, role }) {
  if (page.id === 'directory') {
    return <DoctorDirectory onChooseDoctor={role.id === 'doctor' ? undefined : onChooseDoctor} />;
  }

  if (role.id === 'patient') {
    if (page.id === 'home') return <PatientHome onBook={onBook} onBookFollowup={onBookFollowup} />;
    if (page.id === 'access') return <AuthScreen />;
    if (page.id === 'appointments') return <PatientAppointments onBook={onBook} />;
    if (page.id === 'records') return <PatientRecords />;
    if (page.id === 'inbox') return <PatientInbox />;
    if (page.id === 'profile') return <PatientProfile />;
  }

  if (role.id === 'receptionist') {
    if (page.id === 'desk') return <ReceptionDesk />;
    if (page.id === 'registration') return <ReceptionRegistration onBook={onBook} />;
    if (page.id === 'appointments') return <ReceptionAppointments />;
    if (page.id === 'waiting') return <ReceptionWaiting />;
    if (page.id === 'contact') return <ContactWork />;
    if (page.id === 'collections') return <ReceptionCollections />;
    if (page.id === 'inbox') return <PatientInbox />;
  }

  if (role.id === 'doctor') {
    if (page.id === 'doctorSchedule') return <DoctorSchedule />;
    if (page.id === 'consultations') return <Consultations />;
    if (page.id === 'clinical') return <ClinicalWorkspace />;
    if (page.id === 'followup') return <DoctorFollowup />;
    if (page.id === 'inbox') return <PatientInbox />;
  }

  if (role.id === 'manager') {
    if (page.id === 'operations') return <ManagerOverview />;
    if (page.id === 'desk') return <OperationalAppointmentList title="Appointment desk" />;
    if (page.id === 'appointments') return <OperationalAppointmentList title="Appointments across the clinic" />;
    if (page.id === 'waiting') return <ReceptionWaiting />;
    if (page.id === 'managerSchedule') return <ManagerSchedule />;
    if (page.id === 'contact') return <ContactWork />;
    if (page.id === 'finance') return <ManagerFinance />;
    if (page.id === 'reports') return <ManagerReports />;
    if (page.id === 'settings') return <ManagerSettings />;
    if (page.id === 'inbox') return <PatientInbox />;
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
