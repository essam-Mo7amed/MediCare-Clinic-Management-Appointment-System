import { Link } from 'react-router-dom';
import { findRole } from '@/app/roles.js';
import ThemeToggle from './ThemeToggle.jsx';
import { useAuth } from '@/app/AuthProvider.jsx';
import styles from './TopBar.module.css';

export default function TopBar({ pageTitle, role }) {
  const { session, logout } = useAuth();
  return (
    <header className={styles.topbar}>
      <div className={styles.titleBlock}>
        <p>{role.label} workspace</p>
        <h1>{pageTitle}</h1>
      </div>
      <div className={styles.actions}>
        <span>{session.name}</span>
        {session.roles
          .filter((id) => id !== role.id)
          .map((id) => {
            const other = findRole(id);
            return (
              <Link key={id} to={'/workspace/' + id + '/' + other.firstPage}>
                {other.label} workspace
              </Link>
            );
          })}
        <ThemeToggle />
        <button className={styles.roleToggle} onClick={logout}>
          Sign out
        </button>
      </div>
    </header>
  );
}
