import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { Button, Card } from '@/components/ui/index.js';
import FormField from '@/components/ui/FormField.jsx';
import { useToast } from '@/hooks/useToast.js';
import styles from './PatientProfile.module.css';

const initialProfile = {
  name: 'Mariam Hassan',
  dateOfBirth: '1991-02-15',
  email: 'mariam@example.invalid',
  phone: '',
  preference: 'neither',
};

export default function PatientProfile() {
  const [values, setValues] = useState(initialProfile);
  const [errors, setErrors] = useState({});
  const { showToast } = useToast();

  function update(field, value) {
    setValues((current) => ({ ...current, [field]: value }));
    setErrors((current) => ({ ...current, [field]: '' }));
  }

  function submit(event) {
    event.preventDefault();
    const nextErrors = {};
    if (!values.name.trim()) nextErrors.name = 'Enter your full name.';
    if (values.email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(values.email))
      nextErrors.email = 'Enter a valid email address.';
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;
    showToast(
      'Profile update is simulated. No identity or contact information was saved or verified.',
      'success',
    );
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Profile</p>
        <h2>Your details, at your pace.</h2>
        <span>Contact preferences remain off until a contact method is verified.</span>
      </section>
      <Card className={styles.formCard}>
        <Form className={styles.form} noValidate onSubmit={submit}>
          <FormField error={errors.name} id="profile-name" label="Full name" required>
            <Form.Control
              autoComplete="name"
              onChange={(event) => update('name', event.target.value)}
              required
              value={values.name}
            />
          </FormField>
          <FormField id="profile-birth-date" label="Date of birth">
            <Form.Control
              onChange={(event) => update('dateOfBirth', event.target.value)}
              type="date"
              value={values.dateOfBirth}
            />
          </FormField>
          <FormField
            error={errors.email}
            hint="This example address is unverified."
            id="profile-email"
            label="Email"
          >
            <Form.Control
              aria-describedby="profile-email-hint profile-email-error"
              autoComplete="email"
              onChange={(event) => update('email', event.target.value)}
              type="email"
              value={values.email}
            />
          </FormField>
          <FormField
            hint="Unverified example contact. No message can be sent."
            id="profile-phone"
            label="Phone"
          >
            <Form.Control
              autoComplete="tel"
              onChange={(event) => update('phone', event.target.value)}
              type="tel"
              value={values.phone}
            />
          </FormField>
          <FormField
            hint="External delivery is not connected."
            id="profile-preference"
            label="Notification preference"
          >
            <Form.Select
              onChange={(event) => update('preference', event.target.value)}
              value={values.preference}
            >
              <option value="neither">Neither until verified</option>
              <option value="email">Email after verification</option>
              <option value="sms">SMS after verification</option>
              <option value="both">Both after verification</option>
            </Form.Select>
          </FormField>
          <div className={styles.actions}>
            <Button type="submit" variant="primary">
              Save profile
            </Button>
          </div>
        </Form>
      </Card>
    </div>
  );
}
