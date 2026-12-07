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
  const { setRole, bookingOpen, openBooking, closeBooking } = useDemo();
  const [collapsed, setCollapsed] = useState(false);
  const [aboutOpen, setAboutOpen] = useState(false);
  const [selectedDoctor, setSelectedDoctor] = useState(null);
  const [selectedSlot, setSelectedSlot] = useState('');

  useEffect(() => setRole(role.id), [role.id, setRole]);

  if (!roles.some((item) => item.id === roleId)) {
    return <Navigate replace to={`/workspace/${role.id}/${role.firstPage}`} />;
  }
  if (!page) return <Navigate replace to={`/workspace/${role.id}/${role.firstPage}`} />;

  function bookVisit() {
    setSelectedDoctor(null);
    setSelectedSlot(undefined);
    openBooking();
  }

  function chooseDoctor(doctor, slot) {
    setSelectedDoctor(doctor);
    setSelectedSlot(slot);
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
        onHide={closeBooking}
        show={bookingOpen}
        slot={selectedSlot}
      />
    </div>
  );
}
