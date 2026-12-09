import { Link } from 'react-router-dom';
import Brand from '@/components/layout/Brand.jsx';
import ThemeToggle from '@/components/layout/ThemeToggle.jsx';
import styles from './LandingHeader.module.css';

export default function LandingHeader() {
  return (
    <header className={styles.header}>
      <Brand />
      <Link to="/access">My account</Link>
      <ThemeToggle />
    </header>
  );
}
