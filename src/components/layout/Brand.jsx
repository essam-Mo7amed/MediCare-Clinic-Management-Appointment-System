import { Link } from 'react-router-dom';
import styles from './Brand.module.css';

export default function Brand() {
  return (
    <Link aria-label="MediCare home" className={styles.brand} to="/">
      <span aria-hidden="true" className={styles.mark}>
        M
      </span>
      <span className={styles.name}>MediCare</span>
    </Link>
  );
}
