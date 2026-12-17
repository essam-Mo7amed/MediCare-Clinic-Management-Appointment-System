import { useLanguage } from '@/app/language.js';
import { Search, UserRoundPlus, UserRoundSearch, ArrowRight } from 'lucide-react';
import { Button, Card } from '@/components/ui/index.js';
import styles from './RegisterAndBook.module.css';
import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import DoctorDirectory from '@/features/patient/DoctorDirectory.jsx';

export function RegisterAndBook() {
  const { t } = useLanguage();
  const { request } = useAuth();
  const [query, setQuery] = useState('');
  const [patient, select] = useState(null);
  const [message, notify] = useState('');
  const [busy, setBusy] = useState(false);
  const [revision, refresh] = useState(0);
  const results = useResource(
    query ? '/desk/patients?q=' + encodeURIComponent(query) : null,
    request,
    revision,
  );

  async function register(event) {
    event.preventDefault();
    const body = Object.fromEntries(new FormData(event.currentTarget));
    body.email ||= null;
    setBusy(true);
    try {
      select(await request('/desk/patients', { method: 'POST', body }));
      notify(t('Clinic profile created.'));
    } catch (error) {
      notify(error.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className={styles.page}>
      <div>
        <h2>{t('Register and book')}</h2>
        <p className={styles.hint}>
          {t('Find an existing patient before creating a new profile.')}
        </p>
      </div>
      {patient ? (
        <>
          <Card className={styles.row}>
            <strong>
              {t('Booking for')} {patient.name} · #{patient.id}
            </strong>
            <Button
              onClick={() => {
                select(null);
                notify('');
              }}
            >
              {t('Change patient')}
            </Button>
          </Card>
          <DoctorDirectory key={patient.id} assistedPatient={patient} />
        </>
      ) : (
        <>
          <Card
            title={
              <>
                <UserRoundSearch aria-hidden="true" />
                {t('Find a patient')}
              </>
            }
          >
            <form
              className={styles.search}
              onSubmit={(event) => {
                event.preventDefault();
                setQuery(new FormData(event.currentTarget).get('search').trim());
                refresh((revision) => revision + 1);
              }}
            >
              <label>
                {t('Patient name, phone or number')}{' '}
                <input
                  type="search"
                  placeholder={t('Search by name, phone or patient ID')}
                  required
                  name="search"
                />
              </label>
              <Button type="submit" variant="primary">
                <Search size={18} aria-hidden="true" />
                {t('Find patient')}
              </Button>
            </form>
            {results.loading && <p role="status">{t('Searching…')}</p>}
            {results.error && <p role="alert">{results.error}</p>}
            {results.data?.length === 0 && <p>{t('No matching patients.')}</p>}
            {results.data?.map((result) => (
              <div className={styles.row} key={result.id}>
                <div>
                  <strong>
                    <bdi>{result.name}</bdi> · #{result.id}
                  </strong>
                  <div className={styles.hint}>
                    <bdi>{result.phone}</bdi> {result.email}
                  </div>
                </div>
                <Button
                  onClick={() => {
                    select(result);
                    notify('');
                  }}
                >
                  {t('Select patient')} <ArrowRight size={16} aria-hidden="true" />
                </Button>
              </div>
            ))}
          </Card>
          <Card
            title={
              <>
                <UserRoundPlus aria-hidden="true" />
                {t('New clinic profile')}
              </>
            }
          >
            <form className="workspace-fields" onSubmit={register}>
              <label>
                {t('Full name')} <input required name="name" maxLength={150} />
              </label>
              <label>
                {t('Phone')} <input required name="phone" type="tel" />
              </label>
              <label>
                {t('Email (optional)')} <input name="email" type="email" />
              </label>
              <Button type="submit" variant="primary" disabled={busy}>
                {t('Register patient')}
              </Button>
            </form>
          </Card>
        </>
      )}
      {message && <p role="status">{message}</p>}
    </section>
  );
}
