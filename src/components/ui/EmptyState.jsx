import { Search } from 'lucide-react';
import styles from './EmptyState.module.css';

export default function EmptyState({ action, description, icon: Icon = Search, title }) {
  return (
    <div className={styles.empty}>
      <span className={styles.illustration}>
        <svg aria-hidden="true" viewBox="0 0 96 76">
          <path d="M15 61h66" />
          <path d="M22 54 36 39l10 9 23-26" />
          <circle cx="70" cy="22" r="11" />
        </svg>
        <Icon aria-hidden="true" className={styles.icon} size={22} />
      </span>
      <h2>{title}</h2>
      <p>{description}</p>
      {action}
    </div>
  );
}
