import { Button } from '@/components/ui/index.js';
import styles from './BookingDialogActions.module.css';

export default function BookingDialogActions({ flow, onConfirm, onContinue }) {
  return (
    <>
      <div className={styles.scenarios}>
        <Button
          onClick={() =>
            flow.showConflict(
              'Conflict: this slot is no longer available. No booking was created. Refreshed alternatives: Sun 11:00 or Mon 11:00. Your entered details remain here.',
            )
          }
          variant="quiet"
        >
          Simulate conflict
        </Button>
        <Button
          onClick={() =>
            flow.showChangedTerms(
              'Terms changed since offer. Review the refreshed duration and fee, then accept the terms again.',
            )
          }
          variant="quiet"
        >
          Simulate changed terms
        </Button>
      </div>
      <div className={styles.controls}>
        {flow.step > 0 && (
          <Button onClick={() => flow.setStep(flow.step - 1)} variant="secondary">
            Back
          </Button>
        )}
        {flow.step < 2 ? (
          <Button disabled={flow.blocked} onClick={onContinue} variant="primary">
            Continue
          </Button>
        ) : (
          <Button disabled={Boolean(flow.result)} onClick={onConfirm} variant="primary">
            {flow.result ? 'Confirmed' : 'Confirm booking'}
          </Button>
        )}
      </div>
    </>
  );
}
