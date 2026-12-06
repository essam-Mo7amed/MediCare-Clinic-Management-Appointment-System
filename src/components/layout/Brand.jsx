import { Link } from 'react-router-dom';
import styles from './Brand.module.css';

export default function Brand({ compact = false }) {
  return (
    <Link
      aria-label="MediCare home"
      className={`${styles.brand} ${compact ? styles.compact : ''}`}
      to="/"
    >
      <span aria-hidden="true" className={styles.mark}>
        M
      </span>
      {!compact && <span className={styles.name}>MediCare</span>}
    </Link>
  );
}
