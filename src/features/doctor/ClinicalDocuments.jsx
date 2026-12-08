import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { Button, Card } from '@/components/ui/index.js';
import FormField from '@/components/ui/FormField.jsx';
import { validateDocumentFile } from '@/logic/clinical.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './ClinicalDocuments.module.css';

const feedback = {
  'file-required': 'Choose a local file first. Nothing has been uploaded.',
  'unsupported-type': 'Only PDF, JPEG, and PNG file names are accepted. No file was uploaded.',
  'file-too-large': 'The file exceeds the 10 MB limit. Nothing was uploaded.',
};

export default function ClinicalDocuments() {
  const [file, setFile] = useState(null);
  const [message, setMessage] = useState('');
  const [valid, setValid] = useState(false);
  const { showToast } = useToast();

  function chooseFile(event) {
    const nextFile = event.target.files?.[0] ?? null;
    setFile(nextFile);
    setValid(false);
    setMessage('');
  }

  function validate() {
    const result = validateDocumentFile(file);
    if (!result.valid) {
      setValid(false);
      setMessage(feedback[result.reason]);
      return;
    }
    setValid(true);
    setMessage('Filename extension and size match. Content inspection, scanning, and private storage are not implemented.');
  }

  function release() {
    if (!valid) {
      setMessage('Validate an allowed local file before representing a release. No file was uploaded.');
      return;
    }
    showToast('A release state was previewed only. No file was uploaded, stored, or released.', 'info');
    setMessage('No file is uploaded or saved in this prototype.');
  }

  return (
    <Card className={styles.card} title="Clinical documents">
      <p className={styles.description}>PDF, JPEG, and PNG · maximum 10 MB. Validation here checks only the file name extension and size.</p>
      <FormField id="clinical-document" label="Choose a local file">
        <Form.Control accept="application/pdf,image/jpeg,image/png" onChange={chooseFile} type="file" />
      </FormField>
      {file && <p className={styles.fileName}>Selected: {file.name} · {(file.size / (1024 * 1024)).toFixed(2)} MB</p>}
      <div className={styles.actions}>
        <Button onClick={validate} variant="secondary">Validate file</Button>
        <Button onClick={release} variant="primary">Preview release</Button>
      </div>
      {message && <p aria-live="polite" className={valid ? styles.valid : styles.feedback} role="status">{message}</p>}
      <p className={styles.disclosure}>Real uploads require content inspection, malware scanning, private storage, version retention, release control, and authorization on every download.</p>
    </Card>
  );
}
