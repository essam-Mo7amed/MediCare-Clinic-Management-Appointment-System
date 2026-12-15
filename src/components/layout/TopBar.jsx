import { useLanguage } from '@/app/language.js';
import LanguageToggle from '@/components/layout/LanguageToggle.jsx';
import { Link } from 'react-router-dom';
import { Dropdown } from 'react-bootstrap';
import { Bell, MessageSquare, ChevronDown, UserRound } from 'lucide-react';
import { findRole } from '@/app/roles.js';
import ThemeToggle from './ThemeToggle.jsx';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useNotifications } from '@/app/NotificationProvider.jsx';
import styles from './TopBar.module.css';

export default function TopBar({ pageTitle, role, assistantOpen, onToggleAssistant }) {
  const { ar, t } = useLanguage();
  const { session, logout } = useAuth();
  const notifications = useNotifications();
  const unreadCount = notifications?.unreadCount ?? 0;
  return (
    <header className={styles.topbar}>
      <div className={styles.titleBlock}>
        <p>{ar ? 'مساحة ' + t(role.label) : role.label + ' workspace'}</p>
        <h1>{t(pageTitle)}</h1>
      </div>
      <div className={styles.actions}>
        <Link className={styles.demoButton} to="/review">
          {t('Test guide')}
        </Link>
        <span className={styles.userName}>{session.name}</span>
        <Link
          to={'/workspace/' + role.id + '/inbox'}
          aria-label={
            ar ? 'إشعارات غير مقروءة ' + unreadCount : `Notifications (${unreadCount} unread)`
          }
          className={styles.roleToggle}
        >
          <Bell size={16} aria-hidden="true" />
          <span>{t('Notifications')}</span>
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
            <span>{t('Assistant')}</span>
          </button>
        ) : null}
        <Dropdown
          className={session.roles.length === 1 ? styles.singleRole : undefined}
          align="end"
        >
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
        <LanguageToggle />
        <ThemeToggle />
        <button className={styles.roleToggle} onClick={logout} type="button">
          {t('Sign out')}
        </button>
      </div>
    </header>
  );
}
