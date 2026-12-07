import { useState } from 'react';
import { Button, Form, Modal } from 'react-bootstrap';
import FormField from '@/components/ui/FormField.jsx';

export default function ProfileCompletionDialog({ onHide, onSave, show }) {
  const [fullName, setFullName] = useState('');
  const [error, setError] = useState('');

  function submit(event) {
    event.preventDefault();
    if (!fullName.trim()) {
      setError('Enter your name to complete this profile step.');
      return;
    }
    setError('');
    onSave(fullName.trim());
  }

  return (
    <Modal
      aria-describedby="profile-completion-help"
      aria-labelledby="profile-completion-title"
      centered
      onHide={onHide}
      show={show}
    >
      <Form onSubmit={submit}>
        <Modal.Header closeButton>
          <Modal.Title id="profile-completion-title">Complete your profile</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          <p id="profile-completion-help">
            Your name is collected after the simulated account step, not during registration.
          </p>
          <FormField error={error} id="profile-completion-name" label="Full name" required>
            <Form.Control
              autoComplete="name"
              onChange={(event) => setFullName(event.target.value)}
              value={fullName}
            />
          </FormField>
        </Modal.Body>
        <Modal.Footer>
          <Button type="submit" variant="primary">
            Save profile
          </Button>
        </Modal.Footer>
      </Form>
    </Modal>
  );
}
