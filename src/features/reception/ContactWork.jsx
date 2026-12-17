import styles from './ContactWork.module.css';
import { useRef, useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Button, Card } from '@/components/ui/index.js';

function Contact({ item, editable, refresh, notify }) {
  const { request } = useAuth();
  const path = '/contact-tasks/' + item.id + '/attempts';
  const attempts = useResource(path, request, item.version);
  const [outcome, setOutcome] = useState('Attempted'),
    [channel, setChannel] = useState('Phone'),
    [notes, setNotes] = useState('');
  const [date, setDate] = useState(''),
    [start, setStart] = useState(''),
    [agreement, setAgreement] = useState(false);
  const [busy, setBusy] = useState(false),
    [error, setError] = useState(''),
    [retry, setRetry] = useState(null);
  const lock = useRef(false);
  const [doctorId, setDoctorId] = useState(item.doctorId);
  const accept = outcome === 'Accepted';
  const doctors = useResource(accept && item.typeId !== 2 ? '/Doctors' : null, request);
  const terms = useResource(accept ? '/scheduling/doctor/' + doctorId + '/terms' : null, request);
  const offering = terms.data?.offerings.find((x) => x.typeId === item.typeId);
  const times = useResource(
    accept && offering && date
      ? '/Availability/doctor/' + doctorId + '?typeId=' + item.typeId + '&date=' + date
      : null,
    request,
  );
  async function save() {
    if (lock.current) return;
    lock.current = true;
    setBusy(true);
    setError('');
    const body = retry || {
      expectedVersion: item.version,
      operationKey: crypto.randomUUID(),
      channel,
      outcome,
      notes,
      ...(accept && {
        replacementDoctorId: doctorId,
        startUtc: start,
        termsVersion: offering.termsVersion,
        agreement,
      }),
    };
    try {
      setRetry(body);
      const result = await request(path, { method: 'POST', body });
      notify(
        result.replacementReference
          ? 'Replacement booked · ' + result.replacementReference
          : 'Contact outcome saved · ' + result.state,
      );
      refresh();
    } catch (e) {
      setError(e.message);
      if (e.status === 409) {
        notify(e.message);
        refresh();
      } else if (e.status && e.status < 500) setRetry(null);
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }
  return (
    <Card>
      <h3>
        {item.patient} · {item.state}
      </h3>
      <p>
        {item.doctor} · {item.type} · Clinic cancellation
      </p>
      <p>Original booking {item.originalReference}</p>
      <p>
        {item.phone} {item.email}
      </p>
      {item.replacementReference && <p>Replacement booking {item.replacementReference}</p>}
      {attempts.data?.length > 0 && (
        <ol>
          {attempts.data.map((a) => (
            <li key={a.version}>
              {a.outcome} · {a.channel} · {new Date(a.at).toLocaleString()} · {a.notes}
            </li>
          ))}
        </ol>
      )}
      {attempts.error && <p role="alert">{attempts.error}</p>}
      {editable && !item.resolvedUtc && (
        <>
          <fieldset disabled={!!retry || busy} className="workspace-fields mb-3">
            <label>
              Contact channel{' '}
              <select value={channel} onChange={(e) => setChannel(e.target.value)}>
                {['Phone', 'In person', 'Email'].map((s) => (
                  <option key={s}>{s}</option>
                ))}
              </select>
            </label>
            <label>
              Contact outcome{' '}
              <select
                value={outcome}
                onChange={(e) => {
                  setOutcome(e.target.value);
                  setAgreement(false);
                }}
              >
                {['Attempted', 'Unreachable', 'Declined', 'Accepted'].map((s) => (
                  <option key={s}>{s}</option>
                ))}
              </select>
            </label>
            <label>
              Operational notes{' '}
              <input value={notes} maxLength={500} onChange={(e) => setNotes(e.target.value)} />
            </label>
            {accept && (
              <>
                {terms.data && !offering && <p>The original offering is unavailable.</p>}
                {offering && (
                  <p>
                    {offering.durationMinutes} minutes · {offering.fee.toFixed(2)}{' '}
                    {offering.currency} · {terms.data.timeZoneId} · {terms.data.cancellationHours}{' '}
                    hours’ cancellation notice
                  </p>
                )}
                <label>
                  Replacement doctor{' '}
                  <select
                    disabled={item.typeId === 2}
                    value={doctorId}
                    onChange={(e) => {
                      setDoctorId(Number(e.target.value));
                      setStart('');
                      setAgreement(false);
                    }}
                  >
                    <option value={item.doctorId}>{item.doctor}</option>
                    {doctors.data
                      ?.filter((x) => x.doctorId !== item.doctorId)
                      .map((x) => (
                        <option key={x.doctorId} value={x.doctorId}>
                          {x.displayName} · {x.specializationName}
                        </option>
                      ))}
                  </select>
                </label>
                <label>
                  Replacement date{' '}
                  <input
                    type="date"
                    value={date}
                    onChange={(e) => {
                      setDate(e.target.value);
                      setStart('');
                      setAgreement(false);
                    }}
                  />
                </label>
                <label>
                  Replacement time{' '}
                  <select
                    value={start}
                    onChange={(e) => {
                      setStart(e.target.value);
                      setAgreement(false);
                    }}
                  >
                    <option value="">Choose a time</option>
                    {times.data?.availableSlots.map((x) => (
                      <option key={x.startUtc} value={x.startUtc}>
                        {x.startDateTime.slice(11, 16)} – {x.endDateTime.slice(11, 16)}
                      </option>
                    ))}
                  </select>
                </label>
                {times.data?.availableSlots.length === 0 && <p>No available replacement times.</p>}
                {(times.loading || terms.loading) && (
                  <p role="status">Loading replacement details…</p>
                )}
                <label>
                  <input
                    type="checkbox"
                    checked={agreement}
                    disabled={!start}
                    onChange={(e) => setAgreement(e.target.checked)}
                  />{' '}
                  Patient agreed to this replacement time and terms
                </label>
              </>
            )}
          </fieldset>
          <Button
            variant="primary"
            disabled={busy || (accept && (!agreement || !start || !offering))}
            onClick={save}
          >
            {retry ? 'Retry contact outcome' : 'Save contact outcome'}
          </Button>
        </>
      )}
      {(error || terms.error || times.error) && (
        <p role="alert">{error || terms.error || times.error}</p>
      )}
    </Card>
  );
}
export default function ContactWork({ editable }) {
  const { request } = useAuth();
  const [closed, setClosed] = useState(false),
    [page, setPage] = useState(1),
    [revision, setRevision] = useState(0),
    [notice, notify] = useState('');
  const refresh = () => setRevision((x) => x + 1);
  const list = useResource('/contact-tasks?closed=' + closed + '&page=' + page, request, revision);
  return (
    <section className={styles.page}>
      <h2>Clinic cancellation contacts</h2>
      <div className="workspace-filters">
        <label>
          Contact queue{' '}
          <select
            value={closed ? 'closed' : 'open'}
            onChange={(e) => {
              setClosed(e.target.value === 'closed');
              setPage(1);
            }}
          >
            <option value="open">Open</option>
            <option value="closed">Closed</option>
          </select>
        </label>
        <Button variant="secondary" onClick={refresh}>
          Refresh contacts
        </Button>
      </div>
      {notice && <p role="status">{notice}</p>}
      {list.loading && <p role="status">Loading contacts…</p>}
      {list.error && <p role="alert">{list.error}</p>}
      {list.data?.length === 0 && <p>No contacts in this queue.</p>}
      {list.data?.map((x) => (
        <Contact
          key={x.id + '-' + x.version}
          item={x}
          editable={editable}
          refresh={refresh}
          notify={notify}
        />
      ))}
      {(page > 1 || list.data?.length === 50) && (
        <div>
          <Button disabled={page === 1} onClick={() => setPage(page - 1)}>
            Previous page
          </Button>
          <Button disabled={list.data?.length !== 50} onClick={() => setPage(page + 1)}>
            Next page
          </Button>
        </div>
      )}
    </section>
  );
}
