import { useState } from 'react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button } from '@/components/ui/index.js';
import CollectionDialog from './CollectionDialog.jsx';
import FinanceTotals from './FinanceTotals.jsx';
import styles from './ReceptionCollections.module.css';

export default function ReceptionCollections() {
  const { finance } = useDemo();
  const [dialogOpen, setDialogOpen] = useState(false);

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Collections</p>
        <h2>Record a manual collection with a clear balance.</h2>
        <span>No payment instruments or gateways are connected.</span>
      </section>
      <FinanceTotals finance={finance} />
      <div className={styles.actions}><Button onClick={() => setDialogOpen(true)} variant="primary">Record collection</Button></div>
      <p className={styles.notice}>Collection entry is simulated only. No real payment was processed and no transaction was saved.</p>
      <CollectionDialog onHide={() => setDialogOpen(false)} show={dialogOpen} />
    </div>
  );
}
