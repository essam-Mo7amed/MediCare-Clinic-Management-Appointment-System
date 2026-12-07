import { useState } from 'react';
import { Form, Modal } from 'react-bootstrap';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import FormField from '@/components/ui/FormField.jsx';
import { useToast } from '@/hooks/useToast.js';
import styles from './PrescriptionEditor.module.css';

export default function PrescriptionEditor() {
  const [versions, setVersions] = useState([{ version: 1, status: 'Draft', instructions: '' }]);
  const [voidOpen, setVoidOpen] = useState(false);
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const { showToast } = useToast();
  const current = versions.at(-1);

  function updateInstructions(value) {
    if (current.status !== 'Draft') return;
    setError('');
    setVersions((items) => items.map((item, index) => index === items.length - 1 ? { ...item, instructions: value } : item));
  }

  function finalize() {
    if (!current.instructions.trim()) {
      setError('Enter the prescription instructions before finalizing.');
      return;
    }
    setError('');
    setVersions((items) => items.map((item, index) => index === items.length - 1 ? { ...item, status: 'Finalized' } : item));
    showToast('Prescription finalized in the local demo. No prescription was released or stored.', 'success');
  }

  function createSupersedingVersion() {
    setVersions((items) => [
      ...items.map((item, index) => index === items.length - 1 ? { ...item, status: 'Superseded' } : item),
      { version: items.length + 1, status: 'Draft', instructions: '' },
    ]);
  }

  function voidVersion(event) {
    event.preventDefault();
    if (!reason.trim()) {
      setError('Enter a reason before voiding this version.');
      return;
    }
    setVersions((items) => items.map((item, index) => index === items.length - 1 ? { ...item, status: 'Voided', voidReason: reason.trim() } : item));
    setVoidOpen(false);
    showToast('Prescription version voided in local history only. No clinical record was changed.', 'success');
  }

  return (
    <>
      <Card className={styles.card} title="Prescription history">
        <p className={styles.description}>Author-only drafts require explicit finalization before patient release. No medication suggestions are generated.</p>
        <div className={styles.history}>
          {versions.map((item) => <div className={styles.version} key={item.version}><strong>Version {item.version}</strong><StatusBadge status={item.status} />{item.voidReason && <span>{item.voidReason}</span>}</div>)}
        </div>
        {current.status === 'Draft' ? (
          <>
            <FormField error={error} id="prescription-instructions" label="Instructions" required>
              <Form.Control onChange={(event) => updateInstructions(event.target.value)} rows={4} as="textarea" value={current.instructions} />
            </FormField>
            <Button onClick={finalize} variant="primary">Finalize prescription</Button>
          </>
        ) : current.status === 'Finalized' ? (
          <div className={styles.actions}>
            <Button onClick={createSupersedingVersion} variant="secondary">Create superseding version</Button>
            <Button onClick={() => setVoidOpen(true)} variant="danger">Void with reason</Button>
          </div>
        ) : (
          <p className={styles.description}>This version is closed. Its history remains visible.</p>
        )}
      </Card>
      <Modal aria-describedby="void-description" aria-labelledby="void-title" centered onHide={() => setVoidOpen(false)} show={voidOpen}>
        <Form onSubmit={voidVersion}>
          <Modal.Header closeButton><Modal.Title id="void-title">Void prescription version</Modal.Title></Modal.Header>
          <Modal.Body>
            <p id="void-description">The original version is preserved and linked to this decision.</p>
            <FormField error={error} id="void-reason" label="Reason" required><Form.Control onChange={(event) => { setReason(event.target.value); setError(''); }} rows={3} as="textarea" value={reason} /></FormField>
          </Modal.Body>
          <Modal.Footer><Button onClick={() => setVoidOpen(false)} variant="secondary">Back</Button><Button type="submit" variant="danger">Void version</Button></Modal.Footer>
        </Form>
      </Modal>
    </>
  );
}
