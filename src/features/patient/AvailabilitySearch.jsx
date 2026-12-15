import { useEffect, useState } from 'react';
import { Form } from 'react-bootstrap';
import { useAuth } from '@/app/AuthProvider.jsx';
import { Button, Card, EmptyState, FormField, Skeleton } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import { useResource } from '@/hooks/useResource.js';
import styles from './AvailabilitySearch.module.css';

export default function AvailabilitySearch() {
  const { request } = useAuth();
  const { showToast } = useToast();
  const [query, setQuery] = useState('');
  const [revision, refresh] = useState(0);
  const result = useResource(query ? `/Doctors/available?${query}` : null, request, revision);

  useEffect(() => {
    if (result.error) showToast(result.error, 'error');
  }, [result.error, showToast]);

  function search(event) {
    event.preventDefault();
    const values = new FormData(event.currentTarget);
    const params = new URLSearchParams({
      date: values.get('date'),
      startTime: `${values.get('startTime')}:00`,
      endTime: `${values.get('endTime')}:00`,
      typeId: values.get('typeId'),
    });
    setQuery(params.toString());
  }

  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <p className={styles.eyebrow}>Availability</p>
        <h2>Find doctors for a time</h2>
        <p>Search approved doctors for an exact date and clinic-local time interval.</p>
      </header>

      <Card className={styles.searchCard} title="Search interval">
        <Form className={styles.form} onSubmit={search}>
          <FormField hint="Use the clinic's local calendar date." id="availability-date" label="Date" required>
            <Form.Control name="date" required type="date" />
          </FormField>
          <FormField id="availability-type" label="Appointment type" required>
            <Form.Select defaultValue="1" name="typeId" required>
              <option value="1">Consultation</option>
              <option value="2">Follow-up</option>
            </Form.Select>
          </FormField>
          <FormField id="availability-start" label="Start time" required>
            <Form.Control name="startTime" required type="time" />
          </FormField>
          <FormField id="availability-end" label="End time" required>
            <Form.Control name="endTime" required type="time" />
          </FormField>
          <div className={styles.actions}>
            <Button type="submit" variant="primary">Search doctors</Button>
            {query && <Button onClick={() => setQuery('')}>Clear search</Button>}
          </div>
        </Form>
      </Card>

      {result.loading && <Skeleton lines={4} title />}
      {result.error && (
        <div className={styles.error} role="alert">
          <span>{result.error}</span>
          <Button onClick={() => refresh((value) => value + 1)}>Retry</Button>
        </div>
      )}
      {result.data?.length === 0 && (
        <EmptyState
          description="Try another date or interval. This search does not reserve a time."
          title="No doctors are available for this interval"
        />
      )}
      {result.data?.length > 0 && (
        <section aria-label="Available doctors" className={styles.results}>
          <p className={styles.resultCount}>{result.data.length} doctors match this interval.</p>
          <div className={styles.grid}>
            {result.data.map((doctor) => (
              <Card className={styles.doctor} key={doctor.doctorId}>
                <div className={styles.avatar} aria-hidden="true">
                  {doctor.displayName.slice(0, 1)}
                </div>
                <div>
                  <h3>{doctor.displayName}</h3>
                  <p>{doctor.specializationName}</p>
                  <p>{doctor.city}</p>
                </div>
              </Card>
            ))}
          </div>
          <p className={styles.disclosure}>
            Results are an availability check only. Any booking must be revalidated and confirmed separately.
          </p>
        </section>
      )}
    </div>
  );
}
