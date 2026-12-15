import { Link } from 'react-router-dom';
import Brand from '@/components/layout/Brand.jsx';
import ThemeToggle from '@/components/layout/ThemeToggle.jsx';
import styles from './LandingHeader.module.css';

export default function LandingHeader() {
  return (
    <header className={styles.header}>
      <Brand />
      <nav className={styles.links} aria-label="Clinic links">
        <Link to="/review">Test guide</Link>
        <Link to="/access">My account</Link>
      </nav>
      <ThemeToggle />
    </header>
  );
}
