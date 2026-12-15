import { useLanguage } from '@/app/language.js';
import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { Button, EmptyState } from '@/components/ui/index.js';
import { useResource } from '@/hooks/useResource.js';
import { directoryResults } from '@/logic/directory.js';
import DoctorCard from './DoctorCard.jsx';
import styles from './DoctorDirectory.module.css';

export default function DoctorDirectory({ assistedPatient } = {}) {
  const { t } = useLanguage();
  const [filters, setFilters] = useState('');
  const [revision, retry] = useState(0);
  const doctors = useResource('?' + filters, directoryResults, revision);
  const specialties = useResource('/Specializations', undefined, revision);
  function search(e) {
    e.preventDefault();
    const values = new FormData(e.currentTarget);
    setFilters(
      new URLSearchParams([...values].map(([key, value]) => [key, value.trim()])).toString(),
    );
  }
  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>{t('Find care')}</p>
        <h2>{t('Find a doctor')}</h2>
      </section>
      <form className={styles.filters} onSubmit={search} onReset={() => setFilters('')}>
        <Form.Group controlId="directory-name">
          <Form.Label>{t('Doctor name')}</Form.Label>
          <Form.Control name="name" />
        </Form.Group>
        <Form.Group controlId="directory-city">
          <Form.Label>{t('City')}</Form.Label>
          <Form.Control name="city" />
        </Form.Group>
        <Form.Group controlId="directory-specialty">
          <Form.Label>{t('Specialization')}</Form.Label>
          <Form.Select name="specialty">
            <option value="">{t('All specializations')}</option>
            {specialties.data?.map((s) => (
              <option key={s.specializationId} value={s.specializationId}>
                {s.name}
              </option>
            ))}
          </Form.Select>
        </Form.Group>
        <Button type="submit" variant="primary">
          {t('Search')}
        </Button>
        <Button type="reset">{t('Clear filters')}</Button>
      </form>
      {(specialties.error || doctors.error) && (
        <div role="alert">
          {specialties.error || doctors.error}{' '}
          <Button onClick={() => retry((n) => n + 1)}>{t('Retry')}</Button>
        </div>
      )}
      {doctors.loading && <p role="status">{t('Loading doctors…')}</p>}
      {doctors.data?.length === 0 && (
        <EmptyState
          title={t('No doctors match these filters')}
          description={t('Try another name, city or specialization.')}
        />
      )}
      <div className={styles.grid}>
        {doctors.data?.map((doctor) => (
          <DoctorCard key={doctor.doctorId} doctor={doctor} assistedPatient={assistedPatient} />
        ))}
      </div>
    </div>
  );
}
