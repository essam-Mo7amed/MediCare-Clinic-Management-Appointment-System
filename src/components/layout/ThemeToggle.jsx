import { useLanguage } from '@/app/language.js';
import { Moon, Sun } from 'lucide-react';
import { useTheme } from '@/app/ThemeContext.jsx';
import styles from './ThemeToggle.module.css';

export default function ThemeToggle() {
  const { t } = useLanguage();
  const { theme, toggleTheme } = useTheme();
  const nextTheme = theme === 'dark' ? 'light' : 'dark';
  const Icon = theme === 'dark' ? Sun : Moon;

  return (
    <button
      aria-label={`Switch to ${nextTheme} theme`}
      aria-pressed={theme === 'dark'}
      className={styles.toggle}
      onClick={toggleTheme}
      type="button"
    >
      <Icon aria-hidden="true" size={19} strokeWidth={1.8} />
      <span>{t(theme === 'dark' ? 'Light' : 'Dark')}</span>
    </button>
  );
}
