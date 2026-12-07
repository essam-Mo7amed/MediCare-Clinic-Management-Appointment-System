import { useState } from 'react';
import { Alert } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import { canApproveImpactReview } from '@/logic/operational.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './ManagerSchedule.module.css';

export default function ManagerSchedule() {
  const { data, impactFresh, setImpactFresh } = useDemo();
  const [changed, setChanged] = useState(false);
  const [decision, setDecision] = useState('');
  const { showToast } = useToast();
  const affectedCount = changed ? data.scheduleImpact.changedAffectedCount : data.scheduleImpact.affectedCount;

  function simulateChangedSet() {
    setChanged(true);
    setImpactFresh(false);
    setDecision('The affected set changed. Refresh this review before deciding.');
  }

  function refresh() {
    setImpactFresh(true);
    setDecision(`Impact refreshed: ${affectedCount} synthetic unstarted appointments are listed. This does not block bookings.`);
  }

  function decide(action) {
    if (!canApproveImpactReview(impactFresh)) {
      setDecision('The affected set is stale. Refresh before approving or rejecting; no appointment changed.');
      return;
    }
    showToast(`${action} represented locally. No leave was approved and no appointments were cancelled.`, 'info');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Schedule and leave</p>
        <h2>Review current impact before deciding.</h2>
        <span>Pending leave does not block new bookings. In-progress visits are never auto-ended.</span>
      </section>
      <Card className={styles.feature} title="Proposal impact review">
        <div className={styles.proposal}><span>Proposed absence</span><strong>{data.scheduleImpact.proposal}</strong><small>Private reason is not shown to patients or reception.</small></div>
        <div className={styles.impact}><span>Current affected unstarted appointments</span><strong>{affectedCount} synthetic bookings</strong></div>
        <div className={styles.actions}>
          <Button onClick={simulateChangedSet} variant="secondary">Simulate changed affected set</Button>
          <Button onClick={refresh} variant="secondary">Refresh impact review</Button>
          <Button onClick={() => decide('Approval')} variant="primary">Approve with listed cancellations</Button>
          <Button onClick={() => decide('Rejection')} variant="danger">Reject proposal</Button>
        </div>
        <Alert className={impactFresh ? styles.fresh : styles.stale} role="status" variant={impactFresh ? 'success' : 'warning'}>
          <StatusBadge status={impactFresh ? 'Current' : 'Pending'} /> {decision || 'Refresh the impact review if the affected set changed before approval.'}
        </Alert>
      </Card>
      <Card className={styles.note} title="Decision boundaries">
        <p>Decisions use the current affected set. Withdrawn approved leave does not revive cancelled bookings. Actual consultation timestamps are not editable here.</p>
      </Card>
    </div>
  );
}
