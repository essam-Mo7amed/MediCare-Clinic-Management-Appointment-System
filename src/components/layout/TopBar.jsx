import { ChevronDown, CircleHelp, UserRound } from 'lucide-react';
import { Dropdown } from 'react-bootstrap';
import { useNavigate } from 'react-router-dom';
import { useDemo } from '@/app/DemoProvider.jsx';
import { roles } from '@/app/roles.js';
import Button from '@/components/ui/Button.jsx';
import ThemeToggle from './ThemeToggle.jsx';
import styles from './TopBar.module.css';

export default function TopBar({ pageTitle, onAboutClick, primaryAction }) {
  const navigate = useNavigate();
  const { role, setRole } = useDemo();

  function switchRole(nextRole) {
    setRole(nextRole.id);
    navigate(`/workspace/${nextRole.id}/${nextRole.firstPage}`);
  }

  return (
    <header className={styles.topbar}>
      <div className={styles.titleBlock}>
        <p>{role.label} workspace</p>
        <h1>{pageTitle}</h1>
      </div>
      <div className={styles.actions}>
        <button
          aria-haspopup="dialog"
          className={styles.demoButton}
          onClick={onAboutClick}
          type="button"
        >
          <CircleHelp aria-hidden="true" size={16} /> Demo
        </button>
        <ThemeToggle />
        {primaryAction && (
          <Button onClick={primaryAction.onClick} variant="primary">
            {primaryAction.label}
          </Button>
        )}
        <Dropdown align="end">
          <Dropdown.Toggle
            aria-label={`Switch role. Current role: ${role.label}`}
            className={styles.roleToggle}
            id="role-switcher"
            variant="light"
          >
            <UserRound aria-hidden="true" size={17} />
            <span>{role.label}</span>
            <ChevronDown aria-hidden="true" size={15} />
          </Dropdown.Toggle>
          <Dropdown.Menu className={styles.roleMenu}>
            {roles.map((item) => (
              <Dropdown.Item
                aria-current={item.id === role.id ? 'true' : undefined}
                key={item.id}
                onClick={() => switchRole(item)}
              >
                {item.label}
              </Dropdown.Item>
            ))}
          </Dropdown.Menu>
        </Dropdown>
      </div>
    </header>
  );
}
