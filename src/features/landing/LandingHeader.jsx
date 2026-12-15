import { useLanguage } from '@/app/language.js';
import LanguageToggle from '@/components/layout/LanguageToggle.jsx';
import { Link } from 'react-router-dom';
import Brand from '@/components/layout/Brand.jsx';
import ThemeToggle from '@/components/layout/ThemeToggle.jsx';
import styles from './LandingHeader.module.css';

export default function LandingHeader() {
  const { t } = useLanguage();
  return (
    <header className={styles.header}>
      <Brand />
      <nav className={styles.links} aria-label="Clinic links">
        <Link to="/directory">{t('Find a doctor')}</Link>
        <Link to="/access">{t('My account')}</Link>
      </nav>
      <LanguageToggle />
      <ThemeToggle />
    </header>
  );
}
