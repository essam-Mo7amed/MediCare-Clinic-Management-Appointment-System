import { useState } from 'react';
import { Form, Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import FormField from '@/components/ui/FormField.jsx';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import { validateNoteSections } from '@/logic/clinical.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './ClinicalNoteEditor.module.css';

const sections = [
  { id: 'symptoms', label: 'Symptoms' },
  { id: 'diagnosis', label: 'Diagnosis' },
  { id: 'treatment', label: 'Treatment notes' },
];

export default function ClinicalNoteEditor({ visit }) {
  const { clinicalRecords, updateClinicalRecord } = useDemo();
  const { showToast } = useToast();
  const record = clinicalRecords.find((item) => item.appointmentRef === visit.appointmentRef);
  const values = record?.sections ?? { symptoms: '', diagnosis: '', treatment: '' };
  const finalized = record?.status === 'Finalized';
  const [errors, setErrors] = useState({});
  const [amendmentOpen, setAmendmentOpen] = useState(false);
  const [amendmentReason, setAmendmentReason] = useState('');
  const [amendmentError, setAmendmentError] = useState('');

  function updateSection(section, changes) {
    if (finalized) return;
    const nextSections = { ...values, [section]: { ...values[section], ...changes } };
    updateClinicalRecord(visit.appointmentRef, {
      status: 'Draft',
      author: 'Dr. Yasmine Karim',
      sections: nextSections,
      amendments: record?.amendments ?? [],
    });
    setErrors((current) => ({ ...current, [section]: '', [`${section}Reason`]: '' }));
  }

  function finalize() {
    const validationErrors = validateNoteSections(values);
    if (validationErrors.length) {
      setErrors(Object.fromEntries(validationErrors.map((item) => [item.field, item.message])));
      return;
    }
    updateClinicalRecord(visit.appointmentRef, { status: 'Finalized', author: 'Dr. Yasmine Karim', sections: values, amendments: record?.amendments ?? [] });
    showToast('Note finalized in the local demo. The original is preserved; no clinical record was saved or released.', 'success');
  }

  function appendAmendment(event) {
    event.preventDefault();
    if (!amendmentReason.trim()) {
      setAmendmentError('Enter an amendment reason.');
      return;
    }
    updateClinicalRecord(visit.appointmentRef, {
      amendments: [...(record?.amendments ?? []), { author: 'Dr. Yasmine Karim', reason: amendmentReason.trim(), createdAt: 'Example time' }],
    });
    setAmendmentOpen(false);
    setAmendmentReason('');
    showToast('Amendment appended locally. The finalized original remains unchanged.', 'success');
  }

  return (
    <Card className={styles.card} title="Encounter note">
      <div className={styles.statusLine}><StatusBadge status={record?.status ?? 'Draft'} /><span>Author-only until explicit finalization.</span></div>
      {sections.map((section) => {
        const value = values[section.id] ?? {};
        return (
          <div className={styles.section} key={section.id}>
            <FormField error={errors[section.id]} id={`note-${visit.appointmentRef}-${section.id}`} label={section.label}>
              <Form.Control disabled={finalized} onChange={(event) => updateSection(section.id, { text: event.target.value })} rows={3} as="textarea" value={value.text ?? ''} />
            </FormField>
            <Form.Check
              checked={Boolean(value.notAssessed)}
              disabled={finalized}
              id={`not-assessed-${visit.appointmentRef}-${section.id}`}
              label="Not assessed"
              onChange={(event) => updateSection(section.id, { notAssessed: event.target.checked, text: event.target.checked ? '' : value.text })}
            />
            {value.notAssessed && <FormField error={errors[`${section.id}Reason`]} id={`note-reason-${visit.appointmentRef}-${section.id}`} label="Reason not assessed" required><Form.Control disabled={finalized} onChange={(event) => updateSection(section.id, { reason: event.target.value })} value={value.reason ?? ''} /></FormField>}
          </div>
        );
      })}
      {record?.amendments?.map((amendment, index) => <p className={styles.amendment} key={`${amendment.createdAt}-${index}`}>Amendment appended · {amendment.reason}</p>)}
      <div className={styles.actions}>
        <Button disabled={finalized} onClick={() => showToast('Draft edit represented in memory only. No clinical record was stored.', 'info')} variant="secondary">Save draft</Button>
        <Button disabled={finalized} onClick={finalize} variant="primary">Finalize note</Button>
        {finalized && <Button onClick={() => setAmendmentOpen(true)} variant="secondary">Append amendment</Button>}
      </div>
      <Modal aria-describedby="amendment-description" aria-labelledby="amendment-title" centered onHide={() => setAmendmentOpen(false)} show={amendmentOpen}>
        <Form onSubmit={appendAmendment}>
          <Modal.Header closeButton><Modal.Title id="amendment-title">Append note amendment</Modal.Title></Modal.Header>
          <Modal.Body>
            <p id="amendment-description">The finalized original remains unchanged. This appends an attributed correction.</p>
            <FormField error={amendmentError} id="amendment-reason" label="Amendment reason" required><Form.Control onChange={(event) => { setAmendmentReason(event.target.value); setAmendmentError(''); }} rows={3} as="textarea" value={amendmentReason} /></FormField>
          </Modal.Body>
          <Modal.Footer><Button onClick={() => setAmendmentOpen(false)} variant="secondary">Back</Button><Button type="submit" variant="primary">Append amendment</Button></Modal.Footer>
        </Form>
      </Modal>
    </Card>
  );
}
