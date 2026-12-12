import { Button, Modal } from 'react-bootstrap';
import styles from './PrescriptionPrintDialog.module.css';

export default function PrescriptionPrintDialog({ show, onHide, data }) {
  if (!data) return null;
  const { parties, prescription } = data;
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
          Prescription version {prescription.version} · {prescription.status}
        </p>
        <article className={`${styles.sheet} prescription-print-sheet`}>
          <header>
            <span>MediCare</span>
            <strong>Prescription</strong>
          </header>
          <dl>
            <div>
              <dt>Patient</dt>
              <dd>{parties.patient}</dd>
            </div>
            <div>
              <dt>Doctor</dt>
              <dd>{parties.doctor}</dd>
            </div>
            <div>
              <dt>Issue date</dt>
              <dd>{new Date(prescription.releasedUtc).toLocaleDateString()}</dd>
            </div>
            <div>
              <dt>Version and status</dt>
              <dd>{prescription.version} · {prescription.status}</dd>
            </div>
          </dl>
          <section>
            <h2>Instructions</h2>
            <p>{prescription.instructions}</p>
          </section>
          <ol>{prescription.items.map((item, i) => <li key={i}><strong>{item.medicationName}</strong> · {item.dosage} · {item.frequency} · {item.duration || 'Duration unspecified'}<p>{item.instructions}</p></li>)}</ol>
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
