import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { useToast } from '@/hooks/useToast.js';
import { validateSettings } from '@/logic/clinical.js';
import { Button, Card } from '@/components/ui/index.js';
import FormField from '@/components/ui/FormField.jsx';
import ManagerStaffAdmin from './ManagerStaffAdmin.jsx';
import styles from './ManagerSettings.module.css';

const initial = {
  timeZone: 'Africa/Cairo',
  workingHours: 'Sun–Thu · 09:00–17:00',
  break: '13:00–14:00',
  minimumNoticeHours: '2',
  horizonDays: '30',
  consultationDurationMinutes: '30',
  followupDurationMinutes: '15',
  currency: 'EGP',
};

export default function ManagerSettings() {
  const [values, setValues] = useState(initial);
  const [errors, setErrors] = useState({});
  const { showToast } = useToast();

  function update(field, value) {
    setValues((current) => ({ ...current, [field]: value }));
    setErrors((current) => ({ ...current, [field]: '' }));
  }

  function submit(event) {
    event.preventDefault();
    const nextErrors = Object.fromEntries(validateSettings(values).map((error) => [error.field, error.message]));
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;
    showToast('Settings validated for demonstration only. No clinic configuration changed.', 'success');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Settings and staff</p>
        <h2>Make example settings easy to review.</h2>
        <span>Every value below is an INITIAL SETTING example, not a confirmed clinic policy.</span>
      </section>
      <Card className={styles.settingsCard} title="Current example settings">
        <Form className={styles.form} noValidate onSubmit={submit}>
          <FormField error={errors.timeZone} id="setting-timezone" label="Clinic time zone" required><Form.Control onChange={(event) => update('timeZone', event.target.value)} value={values.timeZone} /></FormField>
          <FormField error={errors.workingHours} id="setting-hours" label="Working hours" required><Form.Control onChange={(event) => update('workingHours', event.target.value)} value={values.workingHours} /></FormField>
          <FormField id="setting-break" label="Break"><Form.Control onChange={(event) => update('break', event.target.value)} value={values.break} /></FormField>
          <FormField error={errors.minimumNoticeHours} id="setting-notice" label="Minimum notice (hours)" required><Form.Control aria-invalid={Boolean(errors.minimumNoticeHours)} min="0" onChange={(event) => update('minimumNoticeHours', event.target.value)} type="number" value={values.minimumNoticeHours} /></FormField>
          <FormField error={errors.horizonDays} id="setting-horizon" label="Maximum booking horizon (days)" required><Form.Control aria-invalid={Boolean(errors.horizonDays)} min="1" onChange={(event) => update('horizonDays', event.target.value)} type="number" value={values.horizonDays} /></FormField>
          <FormField error={errors.consultationDurationMinutes} id="setting-consultation-duration" label="Consultation duration (minutes)" required><Form.Control min="5" onChange={(event) => update('consultationDurationMinutes', event.target.value)} step="5" type="number" value={values.consultationDurationMinutes} /></FormField>
          <FormField error={errors.followupDurationMinutes} id="setting-followup-duration" label="Follow-up duration (minutes)" required><Form.Control min="5" onChange={(event) => update('followupDurationMinutes', event.target.value)} step="5" type="number" value={values.followupDurationMinutes} /></FormField>
          <FormField id="setting-grid" hint="The slot grid is 5 minutes in this interface example." label="Booking grid">
            <Form.Control aria-readonly="true" readOnly value="5 minutes" />
          </FormField>
          <FormField id="setting-currency" label="Currency">
            <Form.Select onChange={(event) => update('currency', event.target.value)} value={values.currency}><option value="EGP">EGP · example</option><option value="unsupported">Unsupported example</option></Form.Select>
          </FormField>
          <div className={styles.formActions}><Button type="submit" variant="primary">Validate settings</Button></div>
        </Form>
      </Card>
      <Card className={styles.history} title="Historical terms stay historical">
        <p>Changing a 24-hour cutoff to 48 hours does not rewrite existing appointment terms. A 30-minute visit changed to 40 minutes leaves an existing 09:00–09:30 appointment unchanged. Time-zone changes are blocked while future active appointments exist.</p>
      </Card>
      <ManagerStaffAdmin />
    </div>
  );
}
