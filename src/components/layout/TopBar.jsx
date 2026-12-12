import { Link } from 'react-router-dom';
import { Bell, MessageSquare } from 'lucide-react';
import { findRole } from '@/app/roles.js';
import ThemeToggle from './ThemeToggle.jsx';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useNotifications } from '@/app/NotificationProvider.jsx';
import styles from './TopBar.module.css';

export default function TopBar({ pageTitle, role, assistantOpen, onToggleAssistant }) {
  const { session, logout } = useAuth();
  const notifications = useNotifications();
  const unreadCount = notifications?.unreadCount ?? 0;
  return (
    <header className={styles.topbar}>
      <div className={styles.titleBlock}>
        <p>{role.label} workspace</p>
        <h1>{pageTitle}</h1>
      </div>
      <div className={styles.actions}>
        <span className={styles.userName}>{session.name}</span>
        <Link
          to={'/workspace/' + role.id + '/inbox'}
          aria-label={`Notifications (${unreadCount} unread)`}
          className={styles.roleToggle}
        >
          <Bell size={16} aria-hidden="true" />
          <span>Notifications</span>
          {unreadCount > 0 ? (
            <span className="badge text-bg-primary rounded-pill">{unreadCount}</span>
          ) : null}
        </Link>
        {onToggleAssistant ? (
          <button
            type="button"
            className={styles.roleToggle}
            aria-expanded={Boolean(assistantOpen)}
            onClick={onToggleAssistant}
          >
            <MessageSquare size={15} aria-hidden="true" />
            <span>Assistant</span>
          </button>
        ) : null}
        {session.roles
          .filter((id) => id !== role.id)
          .map((id) => {
            const other = findRole(id);
            return (
              <Link
                className={styles.roleToggle}
                key={id}
                to={'/workspace/' + id + '/' + other.firstPage}
              >
                {other.label} workspace
              </Link>
            );
          })}
        <ThemeToggle />
        <button className={styles.roleToggle} onClick={logout} type="button">
          Sign out
        </button>
      </div>
    </header>
  );
}
