import { Card, MetricTile } from '@/components/ui/index.js';
import { calculateFinanceTotals } from '@/logic/finance.js';
import styles from './FinanceTotals.module.css';

export default function FinanceTotals({ finance }) {
  const totals = calculateFinanceTotals(finance);
  return (
    <>
      <div className={styles.metrics}>
        <MetricTile detail="Saved at booking; not a charge" label="Scheduled fee snapshot" value={`${finance.scheduledFee ?? 0} EGP`} />
        <MetricTile detail="Saved visit terms are not payment" label="Completed-visit charge" value={`${finance.charge} EGP`} />
        <MetricTile detail="Manual collection entries" label="Recorded collections" value={`${finance.collection} EGP`} />
        <MetricTile detail="Original entry retained" label="Refunds and reversals" value={`${finance.refund} EGP`} />
        <MetricTile detail="Net collections / balance" label="Net and outstanding" value={`${totals.netCollection} / ${totals.balance} EGP`} />
      </div>
      <Card className={styles.example}>
        <strong>How the totals work</strong>
        <p>{finance.charge} EGP charge − {finance.collection} collection + {finance.refund} refund = {totals.netCollection} EGP net collection and {totals.balance} EGP outstanding.</p>
      </Card>
      <Card className={styles.history} title="Entry history">
        {finance.collections.map((entry, index) => (
          <div className={styles.entry} key={`collection-${index}`}>
            <span>Collection · {entry.method}</span><strong>{entry.amount} EGP</strong>
          </div>
        ))}
        {finance.refunds.map((entry, index) => (
          <div className={styles.entry} key={`refund-${index}`}>
            <span>Refund · {entry.reason}</span><strong>{entry.amount} EGP</strong>
          </div>
        ))}
      </Card>
    </>
  );
}
