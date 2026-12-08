import { useState } from 'react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button } from '@/components/ui/index.js';
import CollectionDialog from '@/features/reception/CollectionDialog.jsx';
import FinanceTotals from '@/features/reception/FinanceTotals.jsx';
import styles from './ManagerFinance.module.css';

export default function ManagerFinance() {
  const { finance } = useDemo();
  const [dialog, setDialog] = useState(null);

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Financials</p>
        <h2>Every amount has a clear place.</h2>
        <span>Charge, manual collection, refund, net collection, and balance remain separate.</span>
      </section>
      <FinanceTotals finance={finance} />
      <div className={styles.actions}>
        <Button onClick={() => setDialog('collection')} variant="primary">Record collection</Button>
        <Button onClick={() => setDialog('refund')} variant="danger">Refund or adjust</Button>
      </div>
      <p className={styles.notice}>Adjustments require a reason and preserve the original entry. No transaction or payment is processed.</p>
      <CollectionDialog mode={dialog ?? 'collection'} onHide={() => setDialog(null)} show={dialog !== null} />
    </div>
  );
}
