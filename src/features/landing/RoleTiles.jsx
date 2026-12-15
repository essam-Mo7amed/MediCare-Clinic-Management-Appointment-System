import { useLanguage } from '@/app/language.js';
import {
  ArrowUpRight,
  ChartNoAxesCombined,
  ClipboardList,
  Stethoscope,
  UserRound,
} from 'lucide-react';
import { roles } from '@/app/roles.js';
import styles from './RoleTiles.module.css';

const roleIcons = {
  patient: UserRound,
  receptionist: ClipboardList,
  doctor: Stethoscope,
  manager: ChartNoAxesCombined,
};

export default function RoleTiles({ onSelectRole }) {
  const { t } = useLanguage();
  return (
    <section aria-labelledby="role-heading" className={styles.section} id="roleTiles">
      <div className={styles.intro}>
        <p>{t('Choose your way in')}</p>
        <h2 id="role-heading">{t('Start from your role')}</h2>
      </div>
      <div className={styles.grid}>
        {roles.map((role) => {
          const Icon = roleIcons[role.id];
          return (
            <button
              className={`${styles.tile} ${styles[`tile${role.id[0].toUpperCase()}${role.id.slice(1)}`]} role-tile`}
              key={role.id}
              onClick={() => onSelectRole(role)}
              type="button"
            >
              <span aria-hidden="true" className="role-tile__glow" />
              <span className={styles.iconBox}>
                <Icon aria-hidden="true" size={25} strokeWidth={1.7} />
              </span>
              <span className={styles.tileCopy}>
                <strong>{t(role.label)}</strong>
                <span>{t(role.description)}</span>
              </span>
              <ArrowUpRight aria-hidden="true" className={styles.arrow} size={20} />
            </button>
          );
        })}
      </div>
    </section>
  );
}
