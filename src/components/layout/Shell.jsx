import { Link, Navigate, useParams } from 'react-router-dom';
import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { findRole } from '@/app/roles.js';
import { access } from '@/logic/access.js';
import AppointmentWorkspace from '@/features/patient/AppointmentWorkspace.jsx';
import PatientRecords from '@/features/patient/PatientRecords.jsx';
import PatientBilling from '@/features/patient/PatientBilling.jsx';
import DoctorDirectory from '@/features/patient/DoctorDirectory.jsx';
import PatientHome from '@/features/patient/PatientHome.jsx';
import AccountProfile from '@/features/patient/AccountProfile.jsx';
import ManagerOverview from '@/features/manager/ManagerOverview.jsx';
import ManagerReports from '@/features/manager/ManagerReports.jsx';
import DirectoryAdmin from '@/features/manager/DirectoryAdmin.jsx';
import ManagerStaffAdmin from '@/features/manager/ManagerStaffAdmin.jsx';
import LeaveRequests from '@/features/doctor/LeaveRequests.jsx';
import { ClinicDay } from '@/features/reception/ClinicDay.jsx';
import { RegisterAndBook } from '@/features/reception/RegisterAndBook.jsx';
import CollectionsWorkspace from '@/features/reception/CollectionsWorkspace.jsx';
import ContactWork from '@/features/reception/ContactWork.jsx';
import ScheduleSettings from '@/features/manager/ScheduleSettings.jsx';
import NotificationsInbox from '@/features/notifications/NotificationsInbox.jsx';
import ClinicAssistant from '@/features/assistant/ClinicAssistant.jsx';
import Sidebar from './Sidebar.jsx';
import BottomNav from './BottomNav.jsx';
import TopBar from './TopBar.jsx';
import styles from './Shell.module.css';

export default function Shell() {
  const { roleId, pageId } = useParams();
  const { session } = useAuth();
  const [collapsed, setCollapsed] = useState(false);
  const [assistantOpen, setAssistantOpen] = useState(false);
  const gate = access(session, roleId);
  if (gate === 'signin') return <Navigate replace to="/access" />;
  if (gate === 'denied')
    return (
      <main className="container py-5">
        <h1>Access denied</h1>
        <p>This workspace requires a different role.</p>
        <Link to="/access">Return to my workspace</Link>
      </main>
    );
  const role = findRole(roleId);
  const page = role.navigation.find((item) => item.id === pageId);
  if (!page) return <Navigate replace to={'/workspace/' + roleId + '/' + role.firstPage} />;
  let content = <p>This function is not available yet.</p>;
  if (pageId === 'inbox') content = <NotificationsInbox />;
  if (roleId === 'patient' && pageId === 'home') content = <PatientHome />;
  if (roleId === 'patient' && pageId === 'directory') content = <DoctorDirectory />;
  if (roleId === 'manager' && pageId === 'directoryAdmin') content = <DirectoryAdmin />;
  if (roleId === 'manager' && pageId === 'settings')
    content = <ManagerStaffAdmin />;
  if (roleId === 'manager' && pageId === 'finance') content = <CollectionsWorkspace />;
  if (roleId === 'manager' && pageId === 'reports') content = <ManagerReports />;
  if (roleId === 'receptionist' && pageId === 'collections') content = <CollectionsWorkspace />;
  if (roleId === 'patient' && pageId === 'billing') content = <PatientBilling />;
  if (roleId === 'patient' && ['access', 'profile'].includes(pageId))
    content = <AccountProfile />;
  if (roleId === 'manager' && pageId === 'managerSchedule')
    content = (
      <>
        <LeaveRequests manager />
        <ScheduleSettings />
      </>
    );
  if (roleId === 'doctor' && pageId === 'doctorSchedule')
    content = (
      <>
        <AppointmentWorkspace role={roleId} />
        <LeaveRequests />
        <ScheduleSettings own />
      </>
    );
  if (pageId === 'contact' && ['receptionist', 'manager'].includes(roleId))
    content = <ContactWork editable={roleId === 'receptionist'} />;
  if (pageId === 'appointments') content = <AppointmentWorkspace key={roleId} role={roleId} />;
  if (roleId === 'patient' && pageId === 'records') content = <PatientRecords />;
  if (roleId === 'doctor' && pageId === 'clinical')
    content = <ClinicDay key={`${roleId}-${pageId}`} role={roleId} mode={pageId} />;
  if (roleId === 'receptionist' && pageId === 'registration') content = <RegisterAndBook />;
  if (
    (['manager', 'receptionist'].includes(roleId) && ['desk', 'waiting'].includes(pageId)) ||
    (roleId === 'doctor' && pageId === 'consultations')
  )
    content = (
      <ClinicDay
        key={`${roleId}-${pageId}`}
        role={roleId}
        mode={pageId}
        waiting={pageId === 'waiting'}
      />
    );
  if (roleId === 'manager' && pageId === 'operations')
    content = (
      <>
        <ManagerOverview />
        <ClinicDay role={roleId} mode="operations" />
      </>
    );
  return (
    <div className={styles.shell + ' ' + (collapsed ? styles.collapsed : '')}>
      <Sidebar
        collapsed={collapsed}
        onToggle={() => setCollapsed(!collapsed)}
        role={role}
        pageId={pageId}
      />
      <div className={styles.mainColumn}>
        <TopBar
          role={role}
          pageTitle={page.label}
          assistantOpen={assistantOpen}
          onToggleAssistant={() => setAssistantOpen((v) => !v)}
        />
        <main className={styles.content}>
          {assistantOpen ? (
            <div className="mb-3">
              <ClinicAssistant key={roleId} role={roleId} onClose={() => setAssistantOpen(false)} />
            </div>
          ) : null}
          {content}
        </main>
      </div>
      <BottomNav role={role} pageId={pageId} />
    </div>
  );
}
