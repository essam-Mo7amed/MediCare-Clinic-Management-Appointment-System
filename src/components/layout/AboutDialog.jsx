import { Button, Modal } from 'react-bootstrap';
import styles from './AboutDialog.module.css';

export default function AboutDialog({ show, onHide }) {
  return (
    <Modal
      aria-describedby="about-description"
      aria-labelledby="about-title"
      centered
      contentClassName={styles.content}
      onHide={onHide}
      scrollable
      show={show}
      size="lg"
    >
      <Modal.Header className={styles.header} closeButton>
        <Modal.Title className={styles.title} id="about-title">
          About this prototype
        </Modal.Title>
      </Modal.Header>
      <Modal.Body className={styles.body} id="about-description">
        <p className={styles.lead}>
          MediCare is a local interface preview for one clinic. Every person, appointment, and
          result shown here is synthetic.
        </p>
        <ul className={styles.disclosures}>
          <li>No backend, real account, or secure authorization is connected.</li>
          <li>No real appointments are reserved, and no records are saved.</li>
          <li>No real messages are sent; no payments, uploads, or exports are processed.</li>
          <li>Role selection is for exploration only and does not grant real access.</li>
          <li>Only the light or dark theme preference is stored in this browser.</li>
        </ul>
        <section className={styles.section}>
          <h3>Initial setting examples</h3>
          <p>
            Africa/Cairo, Sunday–Thursday hours, sample schedules, 30-minute consultations,
            15-minute follow-ups, a 5-minute grid, a 2-hour to 30-day booking window, 24-hour change
            cutoffs, and EGP are examples only. Actual clinic settings have not been confirmed.
          </p>
        </section>
        <section className={styles.section}>
          <h3>Open decisions</h3>
          <p>
            Team capacity and dates; integration accounts; booking concurrency and repeat
            submissions; secure clinical files and recovery; identity-link evidence and Manager
            cover; actual operating settings; and readiness for any real-patient pilot remain
            unresolved.
          </p>
        </section>
      </Modal.Body>
      <Modal.Footer className={styles.footer}>
        <Button onClick={onHide} variant="primary">
          Close
        </Button>
      </Modal.Footer>
    </Modal>
  );
}
