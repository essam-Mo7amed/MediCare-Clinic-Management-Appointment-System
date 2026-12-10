import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import DoctorDirectory from '@/features/patient/DoctorDirectory.jsx';

export function RegisterAndBook() {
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
      notify('Clinic profile created.');
    } catch (error) {
      notify(error.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section>
      <h2>Register and book</h2>
      {patient ? (
        <>
          <p>
            Booking for {patient.name} · #{patient.id}
          </p>
          <button
            onClick={() => {
              select(null);
              notify('');
            }}
          >
            Change patient
          </button>
          <DoctorDirectory key={patient.id} assistedPatient={patient} />
        </>
      ) : (
        <>
          <form
            onSubmit={(event) => {
              event.preventDefault();
              setQuery(new FormData(event.currentTarget).get('search').trim());
              refresh((revision) => revision + 1);
            }}
          >
            <label>
              Patient name, phone or number <input required name="search" />
            </label>
            <button>Find patient</button>
          </form>
          {results.loading && <p role="status">Searching…</p>}
          {results.error && <p role="alert">{results.error}</p>}
          {results.data?.length === 0 && <p>No matching patients.</p>}
          {results.data?.map((result) => (
            <p key={result.id}>
              <button
                onClick={() => {
                  select(result);
                  notify('');
                }}
              >
                Select {result.name} · #{result.id}
              </button>{' '}
              {result.phone} {result.email}
            </p>
          ))}
          <form onSubmit={register}>
            <h3>New clinic profile</h3>
            <label>
              Full name <input required name="name" maxLength={150} />
            </label>{' '}
            <label>
              Phone <input required name="phone" type="tel" />
            </label>{' '}
            <label>
              Email (optional) <input name="email" type="email" />
            </label>{' '}
            <button disabled={busy}>Register patient</button>
          </form>
        </>
      )}
      {message && <p role="status">{message}</p>}
    </section>
  );
}
