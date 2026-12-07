import { Button, Modal } from 'react-bootstrap';
import styles from './PrescriptionPrintDialog.module.css';

export default function PrescriptionPrintDialog({ show, onHide }) {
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
              <dd>Synthetic demo patient</dd>
            </div>
            <div>
              <dt>Doctor</dt>
              <dd>Synthetic author placeholder</dd>
            </div>
            <div>
              <dt>Issue date</dt>
              <dd>Example date</dd>
            </div>
            <div>
              <dt>Version and status</dt>
              <dd>Example · Draft (not patient-visible)</dd>
            </div>
          </dl>
          <section>
            <h2>Instructions</h2>
            <p>No real medication or instructions are included.</p>
          </section>
          <footer>For interface review only · no clinical content saved</footer>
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
