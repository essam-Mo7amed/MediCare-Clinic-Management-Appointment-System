import { Navigate, useParams } from 'react-router-dom';
import { useEffect, useState } from 'react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { findRole, roles } from '@/app/roles.js';
import AboutDialog from './AboutDialog.jsx';
import BottomNav from './BottomNav.jsx';
import BookingDialog from '@/features/patient/BookingDialog.jsx';
import Sidebar from './Sidebar.jsx';
import TopBar from './TopBar.jsx';
import WorkspaceContent from './WorkspaceContent.jsx';
import styles from './Shell.module.css';

export default function Shell() {
  const { roleId, pageId } = useParams();
  const role = findRole(roleId);
  const page = role.navigation.find((item) => item.id === pageId);
  const { setRole, bookingOpen, openBooking, closeBooking, data } = useDemo();
  const [collapsed, setCollapsed] = useState(false);
  const [aboutOpen, setAboutOpen] = useState(false);
  const [selectedDoctor, setSelectedDoctor] = useState(null);
  const [selectedSlot, setSelectedSlot] = useState('');
  const [selectedPatient, setSelectedPatient] = useState('');
  const [selectedFollowup, setSelectedFollowup] = useState(null);

  useEffect(() => setRole(role.id), [role.id, setRole]);

  if (!roles.some((item) => item.id === roleId)) {
    return <Navigate replace to={`/workspace/${role.id}/${role.firstPage}`} />;
  }
  if (!page) return <Navigate replace to={`/workspace/${role.id}/${role.firstPage}`} />;

  function bookVisit(patientName = '') {
    const name = typeof patientName === 'string' ? patientName : '';
    setSelectedDoctor(null);
    setSelectedSlot(undefined);
    setSelectedPatient(name);
    setSelectedFollowup(null);
    openBooking();
  }

  function bookFollowup(recommendation) {
    setSelectedFollowup(recommendation);
    setSelectedDoctor(data.doctors.find((item) => item.name === recommendation.doctor) ?? null);
    setSelectedSlot(data.doctors.find((item) => item.name === recommendation.doctor)?.slots[0] ?? '');
    setSelectedPatient(recommendation.patient);
    openBooking();
  }

  function chooseDoctor(doctor, slot) {
    setSelectedFollowup(null);
    setSelectedDoctor(doctor);
    setSelectedSlot(slot);
    setSelectedPatient('');
    openBooking();
  }

  return (
    <div className={`${styles.shell} ${collapsed ? styles.collapsed : ''}`}>
      <Sidebar
        collapsed={collapsed}
        onToggle={() => setCollapsed((value) => !value)}
        pageId={pageId}
        role={role}
      />
      <div className={styles.mainColumn}>
        <TopBar
          onAboutClick={() => setAboutOpen(true)}
          pageTitle={page.label}
          primaryAction={
            role.id === 'patient' ? { label: 'Book a visit', onClick: bookVisit } : undefined
          }
        />
        <main className={styles.content}>
          <WorkspaceContent
            onBook={bookVisit}
            onBookFollowup={bookFollowup}
            onChooseDoctor={chooseDoctor}
            page={page}
            role={role}
          />
        </main>
      </div>
      <BottomNav pageId={pageId} role={role} />
      <AboutDialog onHide={() => setAboutOpen(false)} show={aboutOpen} />
      <BookingDialog
        doctor={selectedDoctor}
        followupRecommendation={selectedFollowup}
        patientName={selectedPatient}
        onHide={closeBooking}
        show={bookingOpen}
        slot={selectedSlot}
      />
    </div>
  );
}
