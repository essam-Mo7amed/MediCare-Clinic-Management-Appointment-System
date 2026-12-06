import { useEffect } from 'react';
import { ArrowLeft } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { useDemo } from '@/app/DemoContext.jsx';
import { findRole } from '@/app/roles.js';
import styles from './WorkspaceRoute.module.css';

export default function WorkspaceRoute() {
  const { roleId, pageId } = useParams();
  const role = findRole(roleId);
  const page = role.navigation.find((item) => item.id === pageId) ?? role.navigation[0];
  const { setRole } = useDemo();

  useEffect(() => setRole(role.id), [role.id, setRole]);

  return (
    <main className={styles.page}>
      <Link className={styles.back} to="/">
        <ArrowLeft aria-hidden="true" size={18} /> Back to MediCare
      </Link>
      <p className={styles.role}>{role.label} workspace</p>
      <h1>{page.label}</h1>
      <p>Your {role.label.toLowerCase()} workspace is ready to explore.</p>
    </main>
  );
}
