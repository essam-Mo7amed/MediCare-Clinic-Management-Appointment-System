import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { SearchCheck, UserRoundPlus } from 'lucide-react';
import FormField from '@/components/ui/FormField.jsx';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import styles from './ReceptionRegistration.module.css';
import { useDemo } from '@/app/DemoProvider.jsx';

export default function ReceptionRegistration({ onBook }) {
  const { data } = useDemo();
  const [values, setValues] = useState({ search: '', name: '', dateOfBirth: '', phone: '', email: '' });
  const [reviewed, setReviewed] = useState(false);
  const [verified, setVerified] = useState(false);
  const [errors, setErrors] = useState({});

  function update(field, value) {
    setValues((current) => ({ ...current, [field]: value }));
    if (field === 'search') setReviewed(false);
    setErrors((current) => ({ ...current, [field]: '' }));
  }

  function reviewDuplicates() {
    if (!values.search.trim()) {
      setErrors({ search: 'Search identity or contact before creating a patient.' });
      return;
    }
    setErrors({});
    setReviewed(true);
  }

  function continueToBooking() {
    const nextErrors = {};
    if (!values.name.trim()) nextErrors.name = 'Enter the patient’s full name.';
    if (!reviewed) nextErrors.search = 'Review possible duplicates first.';
    if (!verified) nextErrors.verification = 'Represent contact verification before assisted booking.';
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;
    onBook(values.name.trim());
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Register and book</p>
        <h2>Start with identity, then review the visit together.</h2>
        <span>Potential duplicates need human review. Records are never auto-merged.</span>
      </section>
      <Card className={styles.card}>
        <div className={styles.cardTitle}><span><SearchCheck aria-hidden="true" size={21} /></span><div><h3>Search existing identity</h3><p>Search synthetic patient details before creating a record.</p></div></div>
        <FormField error={errors.search} id="registration-search" label="Email, phone, or patient name" required>
          <Form.Control onChange={(event) => update('search', event.target.value)} value={values.search} />
        </FormField>
        <Button onClick={reviewDuplicates} variant="secondary">Review possible duplicates</Button>
        {reviewed && (
          <div className={styles.duplicateReview}>
            <strong>Possible match for review</strong>
            <p>{data.registrationDuplicate.name} · {data.registrationDuplicate.detail}</p>
            <StatusBadge status="Pending" />
            <p>No record is linked or merged automatically. Linking an account requires verified contact and a Manager identity decision. Acceptable evidence remains unresolved.</p>
          </div>
        )}
      </Card>
      <Card className={styles.card}>
        <div className={styles.cardTitle}><span><UserRoundPlus aria-hidden="true" size={21} /></span><div><h3>Patient details</h3><p>Registration is simulated; no patient record or account is created.</p></div></div>
        <div className={styles.formGrid}>
          <FormField error={errors.name} id="registration-name" label="Full name" required>
            <Form.Control autoComplete="name" onChange={(event) => update('name', event.target.value)} value={values.name} />
          </FormField>
          <FormField id="registration-date" label="Date of birth">
            <Form.Control onChange={(event) => update('dateOfBirth', event.target.value)} type="date" value={values.dateOfBirth} />
          </FormField>
          <FormField id="registration-phone" label="Phone">
            <Form.Control autoComplete="tel" onChange={(event) => update('phone', event.target.value)} type="tel" value={values.phone} />
          </FormField>
          <FormField id="registration-email" label="Email">
            <Form.Control autoComplete="email" onChange={(event) => update('email', event.target.value)} type="email" value={values.email} />
          </FormField>
        </div>
        <Form.Check
          aria-describedby={errors.verification ? 'verification-error' : 'verification-help'}
          checked={verified}
          className={styles.verification}
          id="registration-verified"
          label="Contact verification represented for this assisted workflow."
          onChange={(event) => { setVerified(event.target.checked); setErrors((current) => ({ ...current, verification: '' })); }}
          type="checkbox"
        />
        <Form.Text id={errors.verification ? 'verification-error' : 'verification-help'} className={errors.verification ? styles.error : ''}>
          {errors.verification || 'This check is illustrative and does not verify a real contact.'}
        </Form.Text>
        <Button onClick={continueToBooking} variant="primary">Continue to booking</Button>
      </Card>
    </div>
  );
}
