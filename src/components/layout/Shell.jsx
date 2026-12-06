import { Navigate, useParams } from 'react-router-dom';
import { useEffect, useState } from 'react';
import { useDemo } from '@/app/DemoContext.jsx';
import { findRole, roles } from '@/app/roles.js';
import AboutDialog from './AboutDialog.jsx';
import BottomNav from './BottomNav.jsx';
import Sidebar from './Sidebar.jsx';
import TopBar from './TopBar.jsx';
import styles from './Shell.module.css';

export default function Shell() {
  const { roleId, pageId } = useParams();
  const role = findRole(roleId);
  const page = role.navigation.find((item) => item.id === pageId);
  const { setRole } = useDemo();
  const [collapsed, setCollapsed] = useState(false);
  const [aboutOpen, setAboutOpen] = useState(false);

  useEffect(() => setRole(role.id), [role.id, setRole]);

  if (!roles.some((item) => item.id === roleId)) {
    return <Navigate replace to={`/workspace/${role.id}/${role.firstPage}`} />;
  }
  if (!page) return <Navigate replace to={`/workspace/${role.id}/${role.firstPage}`} />;

  return (
    <div className={`${styles.shell} ${collapsed ? styles.collapsed : ''}`}>
      <Sidebar
        collapsed={collapsed}
        onToggle={() => setCollapsed((value) => !value)}
        pageId={pageId}
        role={role}
      />
      <div className={styles.mainColumn}>
        <TopBar onAboutClick={() => setAboutOpen(true)} pageTitle={page.label} />
        <main className={styles.content}>
          <section aria-labelledby="workspace-welcome" className={styles.welcome}>
            <p className={styles.eyebrow}>{role.label}</p>
            <h2 id="workspace-welcome">Your next step starts here.</h2>
            <p>{role.description}</p>
            <div className={styles.feature}>
              <span>Current section</span>
              <strong>{page.label}</strong>
              <p>Use your role navigation to move through the clinic workspace.</p>
            </div>
          </section>
        </main>
      </div>
      <BottomNav pageId={pageId} role={role} />
      <AboutDialog onHide={() => setAboutOpen(false)} show={aboutOpen} />
    </div>
  );
}
