import { useState } from 'react';
import { FileCheck2, Printer, ShieldCheck } from 'lucide-react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import PrescriptionPrintDialog from './PrescriptionPrintDialog.jsx';
import styles from './PatientRecords.module.css';

export default function PatientRecords() {
  const [printOpen, setPrintOpen] = useState(false);
  const { data } = useDemo();
  const record = data.patientRecordPreview;

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>My records</p>
        <h2>Released information, in one place.</h2>
        <span>
          Only finalized and released examples are shown here. Draft clinical content stays private.
        </span>
      </section>
      <Card className={styles.feature}>
        <div className={styles.featureIcon}>
          <FileCheck2 aria-hidden="true" size={25} />
        </div>
        <div className={styles.featureBody}>
          <StatusBadge status={record.status} />
          <h3>{record.encounterTitle}</h3>
          <p>{record.encounterDescription}</p>
        </div>
      </Card>
      <div className={styles.list}>
        <Card className={styles.row}>
          <span className={styles.rowIcon}>
            <Printer aria-hidden="true" size={20} />
          </span>
          <div>
            <h3>Prescription history</h3>
            <p>
              {record.prescriptionDescription}
            </p>
          </div>
          <Button onClick={() => setPrintOpen(true)} variant="secondary">
            Open print view
          </Button>
        </Card>
        <Card className={styles.row}>
          <span className={styles.rowIcon}>
            <ShieldCheck aria-hidden="true" size={20} />
          </span>
          <div>
            <h3>Clinical documents</h3>
            <p>
              {record.documentsDescription}
            </p>
          </div>
          <StatusBadge status="Released" />
        </Card>
      </div>
      <PrescriptionPrintDialog onHide={() => setPrintOpen(false)} show={printOpen} />
    </div>
  );
}
