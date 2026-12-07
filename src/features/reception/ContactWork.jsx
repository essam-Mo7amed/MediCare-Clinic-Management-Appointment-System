import { useState } from 'react';
import { Alert, Form, Modal } from 'react-bootstrap';
import { MessageCircleMore, PhoneCall } from 'lucide-react';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './ContactWork.module.css';

export default function ContactWork() {
  const { contacts, updateContact } = useDemo();
  const [selectedIndex, setSelectedIndex] = useState(null);
  const [outcome, setOutcome] = useState('same-doctor');
  const [slot, setSlot] = useState('available');
  const [message, setMessage] = useState('');
  const { showToast } = useToast();
  const contact = selectedIndex === null ? null : contacts[selectedIndex];

  function recordAttempt(index) {
    updateContact(index, { attempts: '1 attempt recorded · simulated' });
    showToast('Contact attempt shown locally. No message or call was sent; the work item remains open.', 'info');
  }

  function confirmOutcome() {
    if (outcome === 'unreachable') {
      updateContact(selectedIndex, { attempts: '1 attempt recorded · still awaiting contact' });
      setMessage('Contact remains open. No replacement was booked and the patient was not marked No-show.');
      return;
    }
    if (outcome === 'declined') {
      updateContact(selectedIndex, { status: 'Completed' });
      setSelectedIndex(null);
      showToast('Patient declined in the local example. No replacement was booked.', 'info');
      return;
    }
    if (slot === 'lost') {
      setMessage('The replacement slot was lost. The original clinic cancellation remains, and contact work is unresolved.');
      return;
    }
    updateContact(selectedIndex, { status: 'Completed' });
    setSelectedIndex(null);
    showToast('Agreement recorded in the local demo only. No replacement appointment was created.', 'success');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Contact work</p>
        <h2>Follow through until the patient has a clear next step.</h2>
        <span>A sent message is not agreement. No external contact service is connected.</span>
      </section>
      <div className={styles.list}>
        {contacts.map((item, index) => (
          <Card className={styles.item} key={`${item.patient}-${index}`}>
            <span className={styles.icon}><MessageCircleMore aria-hidden="true" size={21} /></span>
            <div className={styles.copy}>
              <div className={styles.title}><h3>{item.patient}</h3><StatusBadge status={item.status} /></div>
              <p>{item.original}</p>
              <span>{item.attempts}</span>
              <small>Different doctor needs explicit patient agreement. An author-bound follow-up does not transfer.</small>
            </div>
            <div className={styles.actions}>
              <Button onClick={() => recordAttempt(index)} variant="secondary"><PhoneCall aria-hidden="true" size={15} /> Record attempt</Button>
              {item.status !== 'Completed' && <Button onClick={() => { setSelectedIndex(index); setMessage(''); }} variant="primary">Record agreement</Button>}
            </div>
          </Card>
        ))}
      </div>
      <Modal aria-describedby="contact-agreement-description" aria-labelledby="contact-agreement-title" centered onHide={() => setSelectedIndex(null)} show={selectedIndex !== null}>
        <Modal.Header closeButton><Modal.Title id="contact-agreement-title">Record contact outcome</Modal.Title></Modal.Header>
        <Modal.Body>
          <p id="contact-agreement-description">A replacement requires recorded patient agreement. A sent message does not count as agreement.</p>
          <Form.Group controlId="contact-outcome">
            <Form.Label>Contact outcome</Form.Label>
            <Form.Select onChange={(event) => { setOutcome(event.target.value); setMessage(''); }} value={outcome}>
              <option value="same-doctor">Patient agreed to same doctor</option>
              <option value="different-doctor">Patient agreed to a different doctor</option>
              <option value="declined">Patient declined</option>
              <option value="unreachable">Unreachable · keep open</option>
            </Form.Select>
          </Form.Group>
          <Form.Group className="mt-3" controlId="contact-slot">
            <Form.Label>Replacement slot</Form.Label>
            <Form.Select onChange={(event) => { setSlot(event.target.value); setMessage(''); }} value={slot}>
              <option value="available">Available illustrative slot</option>
              <option value="lost">Simulate a lost replacement slot</option>
            </Form.Select>
          </Form.Group>
          {message && <Alert className={styles.alert} role="status" variant="warning">{message}</Alert>}
        </Modal.Body>
        <Modal.Footer>
          <Button onClick={() => setSelectedIndex(null)} variant="secondary">Back</Button>
          <Button onClick={confirmOutcome} variant="primary">Record outcome</Button>
        </Modal.Footer>
      </Modal>
    </div>
  );
}
