import { useRef, useState } from 'react';
import { Alert, Button, Modal } from 'react-bootstrap';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { changeBody } from '@/logic/appointment-management.js';

export default function AppointmentChangeDialog({ item, mode, close, committed, refresh }) {
  const { request } = useAuth();
  const [date, setDate] = useState(item.localStart.slice(0, 10));
  const [slot, setSlot] = useState('');
  const [reason, setReason] = useState('');
  const [consent, setConsent] = useState(false);
  const [submitted, setSubmitted] = useState(null);
  const [conflict, setConflict] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const lock = useRef(false);
  const move = mode === 'reschedule';
  const path = '/appointments/' + item.reference;
  const options = useResource(
    move && date ? path + '/replacement-slots?date=' + date : null,
    request,
  );
  const term = options.data?.offering;
  async function submit() {
    if (lock.current || conflict || (move && (!consent || !slot))) return;
    lock.current = true;
    setBusy(true);
    setError('');
    const body = submitted || changeBody(item.version, reason, slot, options.data?.termsVersion);
    setSubmitted(body);
    try {
      const receipt = await request(path + '/' + mode, { method: 'POST', body });
      if (receipt?.reference !== item.reference || receipt.version !== item.version + 1)
        throw new Error('Could not verify the response. Retry this change.');
      committed(receipt);
    } catch (e) {
      setError(e.message);
      if (e.status === 409 || e.status === 404) {
        setConflict(true);
        refresh();
      }
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }
  return (
    <Modal
      show
      onHide={busy ? undefined : close}
      backdrop={busy ? 'static' : true}
      keyboard={!busy}
    >
      <Modal.Header closeButton={!busy}>
        <Modal.Title>{move ? 'Reschedule appointment' : 'Cancel appointment'}</Modal.Title>
      </Modal.Header>
      <Modal.Body>
        <p>
          Current reservation · {item.localStart.replace('T', ' ').slice(0, 16)} · {item.doctor}
        </p>
        {move && (
          <>
            <label>
              Replacement date{' '}
              <input
                type="date"
                value={date}
                disabled={!!submitted}
                onChange={(e) => {
                  setDate(e.target.value);
                  setSlot('');
                  setConsent(false);
                }}
              />
            </label>
            {options.loading && <p role="status">Loading replacement times…</p>}
            {options.error && <Alert variant="warning">{options.error}</Alert>}
            {term && (
              <>
                <p>
                  {term.name} · {term.durationMinutes} minutes · {term.fee.toFixed(2)}{' '}
                  {term.currency}
                </p>
                <p>
                  {options.data.policy.timeZoneId} · Changes require{' '}
                  {options.data.policy.cancellationHours} hours’ notice.
                </p>
                <label>
                  Replacement time{' '}
                  <select
                    value={slot}
                    disabled={!!submitted}
                    onChange={(e) => {
                      setSlot(e.target.value);
                      setConsent(false);
                    }}
                  >
                    <option value="">Choose a time</option>
                    {options.data.slots.map((s) => (
                      <option key={s.startUtc} value={s.startUtc}>
                        {s.startDateTime.slice(11, 16)} – {s.endDateTime.slice(11, 16)}
                      </option>
                    ))}
                  </select>
                </label>
                {!options.data.slots.length && <p>No replacement times available.</p>}
                <label className="d-block mt-2">
                  <input
                    type="checkbox"
                    disabled={!slot || !!submitted}
                    checked={consent}
                    onChange={(e) => setConsent(e.target.checked)}
                  />{' '}
                  I agree to the replacement terms
                </label>
              </>
            )}
          </>
        )}
        {!move && <p>Confirm to release this reserved time.</p>}
        <label className="d-block mt-2">
          Reason (optional){' '}
          <input
            maxLength={500}
            value={reason}
            disabled={!!submitted}
            onChange={(e) => setReason(e.target.value)}
          />
        </label>
        {error && <Alert variant="warning">{error}</Alert>}
      </Modal.Body>
      <Modal.Footer>
        <Button variant="secondary" onClick={close} disabled={busy}>
          {conflict ? 'Review latest appointment' : 'Close'}
        </Button>
        {!conflict && (
          <Button onClick={submit} disabled={busy || (move && (!slot || !consent))}>
            {busy
              ? 'Saving…'
              : submitted
                ? 'Retry change'
                : move
                  ? 'Confirm reschedule'
                  : 'Confirm cancellation'}
          </Button>
        )}
      </Modal.Footer>
    </Modal>
  );
}
