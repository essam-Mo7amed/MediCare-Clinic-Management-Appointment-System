import { useLanguage } from '@/app/language.js';
import { PanelLeftClose, PanelLeftOpen } from 'lucide-react';
import { Link } from 'react-router-dom';
import { roleIcons } from './roleIcons.js';
import Brand from './Brand.jsx';
import styles from './Sidebar.module.css';

function getGroups(role) {
  if (role.navigation.length <= 5) return [{ label: '', items: role.navigation }];
  return role.navigation.reduce((groups, item) => {
    const group = groups.find((candidate) => candidate.label === item.group);
    if (group) group.items.push(item);
    else groups.push({ label: item.group, items: [item] });
    return groups;
  }, []);
}

export default function Sidebar({ role, pageId, collapsed, onToggle }) {
  const { ar, t } = useLanguage();
  const groups = getGroups(role);
  const ToggleIcon = collapsed ? PanelLeftOpen : PanelLeftClose;

  return (
    <aside
      aria-label="Primary navigation"
      className={`${styles.sidebar} ${collapsed ? styles.collapsed : ''}`}
    >
      <div className={styles.brandRow}>
        <Brand compact={collapsed} />
        <button
          aria-label={collapsed ? 'Expand navigation' : 'Collapse navigation'}
          aria-pressed={collapsed}
          className={styles.collapseButton}
          onClick={onToggle}
          title={collapsed ? 'Expand navigation' : 'Collapse navigation'}
          type="button"
        >
          <ToggleIcon aria-hidden="true" size={19} />
        </button>
      </div>
      <nav aria-label={`${role.label} navigation`} className={styles.navigation}>
        {groups.map(({ label, items }) => (
          <section aria-label={label || undefined} className={styles.group} key={label || 'main'}>
            {label && <p className={styles.groupLabel}>{t(label)}</p>}
            {items.map((item) => {
              const Icon = roleIcons[item.icon];
              const active = pageId === item.id;
              return (
                <Link
                  aria-current={active ? 'page' : undefined}
                  aria-label={collapsed ? t(item.label) : undefined}
                  className={`${styles.navLink} ${active ? styles.active : ''}`}
                  key={item.id}
                  title={collapsed ? t(item.label) : undefined}
                  to={`/workspace/${role.id}/${item.id}`}
                >
                  <Icon aria-hidden="true" size={19} strokeWidth={1.8} />
                  <span className={styles.navLabel}>{t(item.label)}</span>
                </Link>
              );
            })}
          </section>
        ))}
      </nav>
      {!collapsed && (
        <div className={styles.footer}>
          <span>{t('One clinic')}</span>
          <span>{ar ? 'مساحة ' + t(role.label) : role.label + ' workspace'}</span>
        </div>
      )}
    </aside>
  );
}
