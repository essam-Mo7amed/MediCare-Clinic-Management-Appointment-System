import { useLanguage } from '@/app/language.js';
import { HeartPulse, ShieldCheck } from 'lucide-react';
import styles from './AuthArtPanel.module.css';

export default function AuthArtPanel() {
  const { t } = useLanguage();
  return (
    <section aria-label="MediCare access" className={`${styles.art} auth-art--animated`}>
      <div aria-hidden="true" className={styles.artGlow} />
      <div className={styles.content}>
        <span className={styles.icon}>
          <HeartPulse aria-hidden="true" size={27} />
        </span>
        <h2>{t('Care that keeps you in the loop.')}</h2>
        <p>{t('One place for your visits, reminders, released records, and next steps.')}</p>
        <svg
          aria-hidden="true"
          className="auth-ecg"
          preserveAspectRatio="none"
          viewBox="0 0 640 120"
        >
          <path d="M0 68h180l30-8 22 8h46l24-52 36 96 30-74 26 30h76l30-12 22 12h118" />
        </svg>
        <div className={styles.note}>
          <ShieldCheck aria-hidden="true" size={18} /> A private, thoughtful care experience
        </div>
      </div>
    </section>
  );
}
