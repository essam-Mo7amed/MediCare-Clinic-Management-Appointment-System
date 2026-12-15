import { useLanguage } from '@/app/language.js';
import { ArrowDown, ArrowRight } from 'lucide-react';
import styles from './HeroSection.module.css';

export default function HeroSection({ bookingPreview, onBookVisit, onChooseRole }) {
  const { t } = useLanguage();
  return (
    <section aria-labelledby="hero-title" className={styles.hero}>
      <div aria-hidden="true" className={styles.blobs}>
        <span className={`${styles.blob} ${styles.blobPrimary}`} />
        <span className={`${styles.blob} ${styles.blobSecondary}`} />
        <span className={`${styles.blob} ${styles.blobMint}`} />
      </div>
      <svg
        aria-hidden="true"
        className={styles.ecg}
        preserveAspectRatio="none"
        viewBox="0 0 1200 160"
      >
        <defs>
          <linearGradient id="landing-ecg-gradient" x1="0" x2="1" y1="0" y2="0">
            <stop offset="0%" stopColor="var(--brand-primary)" />
            <stop offset="55%" stopColor="var(--brand-secondary)" />
            <stop offset="100%" stopColor="var(--brand-mint)" />
          </linearGradient>
        </defs>
        <path
          className="landing-ecg__path"
          d="M0 90H300l30-10 20 10h40l25-70 40 140 35-110 25 40h60l30-14 20 14H1200"
          fill="none"
          pathLength="1"
          stroke="url(#landing-ecg-gradient)"
          strokeLinecap="round"
          strokeLinejoin="round"
          strokeWidth="4"
        />
      </svg>
      <div className={styles.content}>
        <div className={styles.copy}>
          <h1 id="hero-title">
            {t('See a doctor.')}
            <br />
            <span>{t('Not a waiting room.')}</span>
          </h1>
          <p>
            {t(
              "Pick a doctor, pick a time, and you're booked. Reminders, records, and follow-ups all live in one place.",
            )}
          </p>
          <div className={styles.actions}>
            <button className={styles.primaryAction} onClick={onBookVisit} type="button">
              {t('Book a visit')} <ArrowRight aria-hidden="true" size={19} />
            </button>
            <button className={styles.secondaryAction} onClick={onChooseRole} type="button">
              {t('I work at the clinic')} <ArrowDown aria-hidden="true" size={17} />
            </button>
          </div>
        </div>
        {bookingPreview}
      </div>
    </section>
  );
}
