import { useState } from 'react';
import { Form, Modal } from 'react-bootstrap';
import FormField from '@/components/ui/FormField.jsx';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import styles from './ClinicalNoteEditor.module.css';

const sections = [
  { id: 'symptoms', label: 'Symptoms' },
  { id: 'diagnosis', label: 'Diagnosis' },
  { id: 'treatmentNotes', label: 'Treatment notes' },
];

export default function ClinicalNoteEditor({ record, save, visit, busy }) {
  const [amendmentOpen, setAmendmentOpen] = useState(false);
  const [error, setError] = useState('');
  const draft = !record || record.status === 'Draft';
  const version = { expectedVersion: record?.version ?? 0 };

  function fields(values, prefix, disabled = false) {
    return sections.map(({ id, label }) => (
      <div className={styles.section} key={id}>
        <FormField id={prefix + id} label={label} required>
          <Form.Control
            name={id}
            as="textarea"
            rows={3}
            disabled={disabled}
            maxLength={12000}
            defaultValue={values?.[id] ?? ''}
            required
          />
        </FormField>
      </div>
    ));
  }

  async function submit(event, amendment) {
    event.preventDefault();
    const body = { ...Object.fromEntries(new FormData(event.currentTarget)), ...version };
    const failure = await save(
      amendment ? '/record/amendments' : '/record',
      body,
      amendment ? 'POST' : 'PUT',
    );
    if (amendment && failure) setError(failure);
  }

  return (
    <Card className={styles.card} title="Encounter note">
      <div className={styles.statusLine}>
        <StatusBadge status={record?.status ?? 'Draft'} />
      </div>
      <Form onSubmit={(event) => submit(event, false)}>
        {fields(record, 'note-', !draft)}
        {draft && (
          <Button type="submit" variant="secondary">
            Save clinical draft
          </Button>
        )}
      </Form>
      {record?.amendments.map((item) => (
        <p className={styles.amendment} key={item.version}>
          Amendment {item.version} · {item.reason} · {item.symptoms} · {item.diagnosis} ·{' '}
          {item.treatmentNotes}
        </p>
      ))}
      <div className={styles.actions}>
        {record?.status === 'Draft' && visit.status === 'Completed' && (
          <Button onClick={() => save('/record/finalize', version)}>Finalize record</Button>
        )}
        {record?.status === 'Finalized' && (
          <Button onClick={() => save('/record/release', version)}>Release record</Button>
        )}
        {!draft && (
          <Button
            onClick={() => {
              setError('');
              setAmendmentOpen(true);
            }}
            variant="secondary"
          >
            Append amendment
          </Button>
        )}
      </div>
      <Modal
        aria-labelledby="amendment-title"
        centered
        onHide={() => setAmendmentOpen(false)}
        show={amendmentOpen}
      >
        <Form onSubmit={(event) => submit(event, true)}>
          <Modal.Header closeButton>
            <Modal.Title id="amendment-title">Append note amendment</Modal.Title>
          </Modal.Header>
          <Modal.Body>
            {fields(record?.amendments.at(-1) ?? record, 'amend-')}
            <FormField id="amendment-reason" label="Amendment reason" required>
              <Form.Control name="reason" as="textarea" rows={3} maxLength={1000} required />
            </FormField>
            {error && <p role="alert">{error}</p>}
          </Modal.Body>
          <Modal.Footer>
            <Button onClick={() => setAmendmentOpen(false)} variant="secondary">
              Back
            </Button>
            <Button type="submit" disabled={busy}>
              Append amendment
            </Button>
          </Modal.Footer>
        </Form>
      </Modal>
    </Card>
  );
}
