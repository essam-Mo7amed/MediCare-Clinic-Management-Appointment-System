import { useLanguage } from '@/app/language.js';
import { MoreHorizontal } from 'lucide-react';
import { useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { Offcanvas } from 'react-bootstrap';
import { roleIcons } from './roleIcons.js';
import styles from './BottomNav.module.css';

export default function BottomNav({ role, pageId }) {
  const { ar, t } = useLanguage();
  const [openedPath, setOpenedPath] = useState(null);
  const location = useLocation();
  const moreOpen = openedPath === location.pathname;
  const primaryItems = role.navigation.slice(0, 4);
  const moreItems = role.navigation.slice(4);

  function renderLink(item, closeSheet = false) {
    const Icon = roleIcons[item.icon];
    const active = pageId === item.id;
    return (
      <Link
        aria-current={active ? 'page' : undefined}
        className={`${styles.navItem} ${active ? styles.active : ''}`}
        key={item.id}
        onClick={() => closeSheet && setOpenedPath(null)}
        to={`/workspace/${role.id}/${item.id}`}
      >
        <Icon aria-hidden="true" size={19} strokeWidth={1.8} />
        <span>{t(item.label)}</span>
      </Link>
    );
  }

  return (
    <>
      <nav aria-label={`${role.label} quick navigation`} className={styles.bottomNav}>
        {primaryItems.map((item) => renderLink(item))}
        {moreItems.length > 0 && (
          <button
            aria-expanded={moreOpen}
            className={`${styles.navItem} ${moreOpen ? styles.active : ''}`}
            onClick={() => setOpenedPath(location.pathname)}
            type="button"
          >
            <MoreHorizontal aria-hidden="true" size={20} />
            <span>{t('More')}</span>
          </button>
        )}
      </nav>
      <Offcanvas
        aria-labelledby="more-navigation-title"
        className={styles.sheet}
        onHide={() => setOpenedPath(null)}
        placement="bottom"
        show={moreOpen}
      >
        <Offcanvas.Header closeButton>
          <Offcanvas.Title id="more-navigation-title">
            {ar ? 'المزيد' : 'More from ' + role.label}
          </Offcanvas.Title>
        </Offcanvas.Header>
        <Offcanvas.Body>
          <nav aria-label={`${role.label} more navigation`} className={styles.moreList}>
            {moreItems.map((item) => renderLink(item, true))}
          </nav>
        </Offcanvas.Body>
      </Offcanvas>
    </>
  );
}
