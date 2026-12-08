import { Check } from 'lucide-react';
import styles from './Stepper.module.css';

export default function Stepper({ activeStep, steps, title = 'Progress' }) {
  const progress = steps.length > 1 ? (activeStep / (steps.length - 1)) * 100 : 0;

  return (
    <nav aria-label={title} className={styles.stepper}>
      <span aria-hidden="true" className={styles.track}>
        <span className={styles.progress} style={{ '--progress': `${progress}%` }} />
      </span>
      <ol>
        {steps.map((step, index) => {
          const complete = index < activeStep;
          const current = index === activeStep;
          return (
            <li aria-current={current ? 'step' : undefined} className={styles.step} key={step}>
              <span className={`${styles.number} ${complete || current ? styles.active : ''}`}>
                {complete ? <Check aria-hidden="true" size={14} /> : index + 1}
              </span>
              <span>{step}</span>
            </li>
          );
        })}
      </ol>
    </nav>
  );
}
