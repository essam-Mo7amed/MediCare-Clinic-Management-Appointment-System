import { Button, Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import styles from './PrescriptionPrintDialog.module.css';

export default function PrescriptionPrintDialog({ show, onHide }) {
  const { data } = useDemo();
  const preview = data.prescriptionPrintPreview;
  function printPreview() {
    window.print();
  }

  return (
    <Modal
      aria-describedby="prescription-print-description"
      aria-labelledby="prescription-print-title"
      centered
      onHide={onHide}
      show={show}
    >
      <Modal.Header closeButton>
        <Modal.Title id="prescription-print-title">Prescription print preview</Modal.Title>
      </Modal.Header>
      <Modal.Body>
        <p id="prescription-print-description">
          Synthetic layout only. No prescription has been created, finalized, released, or stored.
        </p>
        <article className={`${styles.sheet} prescription-print-sheet`}>
          <header>
            <span>MediCare</span>
            <strong>Prescription</strong>
          </header>
          <dl>
            <div>
              <dt>Patient</dt>
              <dd>{preview.patient}</dd>
            </div>
            <div>
              <dt>Doctor</dt>
              <dd>{data.doctors[0].name}</dd>
            </div>
            <div>
              <dt>Issue date</dt>
              <dd>{preview.issueDate}</dd>
            </div>
            <div>
              <dt>Version and status</dt>
              <dd>{preview.versionStatus}</dd>
            </div>
          </dl>
          <section>
            <h2>Instructions</h2>
            <p>{preview.instructions}</p>
          </section>
          <footer>{preview.footer}</footer>
        </article>
      </Modal.Body>
      <Modal.Footer>
        <Button onClick={onHide} variant="secondary">
          Close
        </Button>
        <Button onClick={printPreview} variant="primary">
          Print preview
        </Button>
      </Modal.Footer>
    </Modal>
  );
}
