import { useState } from 'react';
import { CalendarClock } from 'lucide-react';
import { Alert, Form, Modal } from 'react-bootstrap';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './DoctorSchedule.module.css';

const agenda = [
  { time: '09:00–09:30', label: 'Published working interval · consultation slot' },
  { time: '10:30–11:00', label: 'Scheduled appointment · actual arrival not recorded' },
  { time: '13:00–14:00', label: 'Break · INITIAL SETTING example' },
];

export default function DoctorSchedule() {
  const [dialogOpen, setDialogOpen] = useState(false);
  const [proposalType, setProposalType] = useState('Leave request');
  const [interval, setInterval] = useState('');
  const [reason, setReason] = useState('');
  const [proposal, setProposal] = useState(null);
  const { showToast } = useToast();

  function submitProposal(event) {
    event.preventDefault();
    if (!interval) return;
    setProposal({ type: proposalType, interval, reason: reason.trim() });
    setDialogOpen(false);
    showToast('Proposal shown as pending. Public availability is unchanged.', 'success');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>My schedule</p>
        <h2>See your day at a glance.</h2>
        <span>Agenda lists remain the primary, keyboard-friendly schedule view.</span>
      </section>
      <Card className={styles.agenda} title="Today · synthetic clinic agenda">
        <div className={styles.rows}>
          {agenda.map((item) => <div className={styles.row} key={item.time}><strong>{item.time}</strong><span>{item.label}</span></div>)}
        </div>
      </Card>
      <div className={styles.actions}>
        <Button onClick={() => { setProposalType('Working-time proposal'); setDialogOpen(true); }} variant="secondary"><CalendarClock aria-hidden="true" size={17} /> Propose working time</Button>
        <Button onClick={() => { setProposalType('Leave request'); setDialogOpen(true); }} variant="primary">Request leave</Button>
      </div>
      {proposal && <Alert className={styles.pending} variant="info"><StatusBadge status="Pending" /> {proposal.type} · {proposal.interval}. It does not open or block slots until Manager review.</Alert>}
      <Modal aria-describedby="proposal-description" aria-labelledby="proposal-title" centered onHide={() => setDialogOpen(false)} show={dialogOpen}>
        <Form onSubmit={submitProposal}>
          <Modal.Header closeButton><Modal.Title id="proposal-title">Schedule or leave proposal</Modal.Title></Modal.Header>
          <Modal.Body>
            <p id="proposal-description">Your proposal remains pending until Manager review. Pending leave does not block bookings, and you cannot approve your own request.</p>
            <Form.Group controlId="proposal-kind"><Form.Label>Proposal type</Form.Label><Form.Select onChange={(event) => setProposalType(event.target.value)} value={proposalType}><option>Leave request</option><option>Working-time proposal</option></Form.Select></Form.Group>
            <Form.Group className="mt-3" controlId="proposal-interval"><Form.Label>Interval</Form.Label><Form.Control onChange={(event) => setInterval(event.target.value)} required type="datetime-local" value={interval} /></Form.Group>
            <Form.Group className="mt-3" controlId="proposal-reason"><Form.Label>Private reason</Form.Label><Form.Control onChange={(event) => setReason(event.target.value)} rows={2} as="textarea" value={reason} /><Form.Text>This reason is not shown to patients or reception.</Form.Text></Form.Group>
          </Modal.Body>
          <Modal.Footer><Button onClick={() => setDialogOpen(false)} variant="secondary">Cancel</Button><Button type="submit" variant="primary">Submit proposal</Button></Modal.Footer>
        </Form>
      </Modal>
    </div>
  );
}
