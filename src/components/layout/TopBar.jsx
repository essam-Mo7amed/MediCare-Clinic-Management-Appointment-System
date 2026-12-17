import { useLanguage } from '@/app/language.js';
import { Link } from 'react-router-dom';
import { Dropdown } from 'react-bootstrap';
import { Bell, MessageSquare, ChevronDown, UserRound, LogOut } from 'lucide-react';
import { findRole } from '@/app/roles.js';
import ThemeToggle from './ThemeToggle.jsx';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useNotifications } from '@/app/NotificationProvider.jsx';
import styles from './TopBar.module.css';

export default function TopBar({ pageTitle, role }) {
  const { ar, t } = useLanguage();
  const { session, logout } = useAuth();
  const notifications = useNotifications();
  const unreadCount = notifications?.unreadCount ?? 0;
  return (
    <header className={styles.topbar}>
      <div className={styles.titleBlock}>
        <p>{ar ? 'مساحة عمل ' + t(role.label) : role.label + ' workspace'}</p>
        <h1>{t(pageTitle)}</h1>
      </div>
      <div className={styles.actions}>
        <span className={styles.userName}>{session.name}</span>
        <Link
          to={'/workspace/' + role.id + '/inbox'}
          aria-label={`Notifications (${unreadCount} unread)`}
          className={styles.roleToggle}
        >
          <Bell size={16} aria-hidden="true" />
          <span>{t('Notifications')}</span>
          {unreadCount > 0 ? (
            <span className="badge text-bg-primary rounded-pill">{unreadCount}</span>
          ) : null}
        </Link>
        {role.navigation.some((item) => item.id === 'assistant') ? (
          <Link
            aria-label={t('Assistant')}
            className={styles.roleToggle}
            to={'/workspace/' + role.id + '/assistant'}
          >
            <MessageSquare size={15} aria-hidden="true" />
            <span>{t('Assistant')}</span>
          </Link>
        ) : null}
        {session.roles.length > 1 && (
          <Dropdown align="end">
            <Dropdown.Toggle
              aria-label={`Switch role. Current role: ${role.label}`}
              className={styles.roleToggle}
              id="role-switcher"
              variant="light"
            >
              <UserRound aria-hidden="true" size={17} />
              <span>{t(role.label)}</span>
              <ChevronDown aria-hidden="true" size={15} />
            </Dropdown.Toggle>
            <Dropdown.Menu className={styles.roleMenu}>
              {session.roles.map(findRole).map((item) => (
                <Dropdown.Item
                  aria-current={item.id === role.id ? 'true' : undefined}
                  key={item.id}
                  as={Link}
                  to={'/workspace/' + item.id + '/' + item.firstPage}
                >
                  {t(item.label)}
                </Dropdown.Item>
              ))}
            </Dropdown.Menu>
          </Dropdown>
        )}
        <ThemeToggle />
        <button
          aria-label={t('Sign out')}
          className={styles.roleToggle}
          onClick={logout}
          type="button"
        >
          <LogOut size={16} aria-hidden="true" />
          <span>{t('Sign out')}</span>
        </button>
      </div>
    </header>
  );
}
