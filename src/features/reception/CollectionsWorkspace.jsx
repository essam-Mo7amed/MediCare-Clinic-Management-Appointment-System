import { useRef, useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Button, Card } from '@/components/ui/index.js';

function ChargeCard({ charge, open, onToggle, refresh, notify }) {
  const { request } = useAuth();
  const [revision, setRevision] = useState(0);
  const detail = useResource(
    open ? '/finance/charges/' + charge.reference : null,
    request,
    revision,
  );
  const [amount, setAmount] = useState(charge.outstandingBalance.toFixed(2));
  const [method, setMethod] = useState('Cash');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [pendingBody, setPendingBody] = useState(null);
  const lock = useRef(false);

  const current = detail.data?.charge || charge;
  const payments = detail.data?.payments || [];

  async function submit(e) {
    e.preventDefault();
    if (lock.current || busy) return;
    const numeric = Number(amount);
    if (!Number.isFinite(numeric) || numeric <= 0) {
      setError('Enter a positive payment amount in EGP.');
      return;
    }
    if (numeric > current.outstandingBalance) {
      setError('Payment cannot exceed the remaining outstanding balance.');
      return;
    }
    lock.current = true;
    setBusy(true);
    setError('');
    const body = pendingBody || {
      amount: Number(numeric.toFixed(2)),
      method,
      idempotencyKey: crypto.randomUUID(),
      note: note.trim() || null,
    };
    try {
      setPendingBody(body);
      const saved = await request('/finance/charges/' + charge.reference + '/payments', {
        method: 'POST',
        body,
      });
      setPendingBody(null);
      setNote('');
      setAmount(saved.charge.outstandingBalance.toFixed(2));
      notify(
        `Recorded ${saved.payment.amount.toFixed(2)} ${saved.payment.currency} · Status: ${saved.charge.paymentStatus}`,
      );
      setRevision((r) => r + 1);
      refresh();
    } catch (err) {
      setError(err.message);
      if (!err.status || err.status < 500) {
        setPendingBody(null);
      }
      if (err.status === 409) {
        setRevision((r) => r + 1);
        refresh();
      }
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }

  return (
    <Card>
      <h3>
        {current.patientName} · {current.paymentStatus}
      </h3>
      <p>
        {current.doctorName} · {current.typeName} · {current.localStart.replace('T', ' ').slice(0, 16)}
      </p>
      <p>Reference {current.reference}</p>
      <p>
        Agreed fee {current.fee.toFixed(2)} {current.currency} · Paid {current.totalPaid.toFixed(2)}{' '}
        {current.currency} · Outstanding {current.outstandingBalance.toFixed(2)} {current.currency}
      </p>
      <Button variant="secondary" onClick={onToggle}>
        {open ? 'Hide billing details' : 'Manage payments'}
      </Button>
      {open && (
        <div className="d-grid gap-2 mt-3">
          {detail.loading && <p role="status">Loading payments…</p>}
          {detail.error && <p role="alert">{detail.error}</p>}
          {payments.length > 0 && (
            <ol>
              {payments.map((p) => (
                <li key={p.id}>
                  {p.amount.toFixed(2)} {p.currency} · {p.method} ·{' '}
                  {new Date(p.recordedUtc).toLocaleString()} · {p.recordedBy}
                  {p.note ? ` · ${p.note}` : ''}
                </li>
              ))}
            </ol>
          )}
          {payments.length === 0 && !detail.loading && <p>No payments recorded yet.</p>}
          {current.outstandingBalance > 0 && (
            <form className="d-grid gap-2" onSubmit={submit}>
              <label>
                Payment amount (EGP){' '}
                <input
                  type="number"
                  step="0.01"
                  min="0.01"
                  max={current.outstandingBalance.toFixed(2)}
                  required
                  disabled={!!pendingBody || busy}
                  value={amount}
                  onChange={(e) => setAmount(e.target.value)}
                />
              </label>
              <label>
                Payment method{' '}
                <select
                  disabled={!!pendingBody || busy}
                  value={method}
                  onChange={(e) => setMethod(e.target.value)}
                >
                  <option value="Cash">Cash</option>
                  <option value="Card">Card</option>
                  <option value="BankTransfer">BankTransfer</option>
                </select>
              </label>
              <label>
                Reference or note{' '}
                <input
                  maxLength={200}
                  disabled={!!pendingBody || busy}
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                />
              </label>
              <Button type="submit" disabled={busy}>
                {pendingBody ? 'Retry payment' : 'Record payment'}
              </Button>
            </form>
          )}
          {error && <p role="alert">{error}</p>}
        </div>
      )}
    </Card>
  );
}

export default function CollectionsWorkspace() {
  const { request } = useAuth();
  const [status, setStatus] = useState('');
  const [q, setQ] = useState('');
  const [search, setSearch] = useState('');
  const [revision, setRevision] = useState(0);
  const [expandedRef, setExpandedRef] = useState(null);
  const [notice, setNotice] = useState('');
  const refresh = () => setRevision((r) => r + 1);

  const params = new URLSearchParams();
  if (status) params.set('status', status);
  if (search) params.set('q', search);

  const charges = useResource('/finance/charges?' + params.toString(), request, revision);
  const history = useResource('/finance/payments', request, revision);

  return (
    <section className="d-grid gap-3">
      <h2>Appointment billing and collections</h2>
      <div className="d-flex flex-wrap gap-2 align-items-end">
        <label>
          Payment status{' '}
          <select value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">All</option>
            <option value="Unpaid">Unpaid</option>
            <option value="PartiallyPaid">PartiallyPaid</option>
            <option value="Paid">Paid</option>
          </select>
        </label>
        <label>
          Search patient, doctor or reference{' '}
          <input value={q} onChange={(e) => setQ(e.target.value)} />
        </label>
        <Button type="button" onClick={() => setSearch(q.trim())}>
          Filter charges
        </Button>
        <Button variant="secondary" type="button" onClick={refresh}>
          Refresh
        </Button>
      </div>
      {notice && <p role="status">{notice}</p>}
      {charges.loading && <p role="status">Loading completed charges…</p>}
      {charges.error && <p role="alert">{charges.error}</p>}
      {charges.data?.length === 0 && <p>No eligible completed appointment charges match.</p>}
      {charges.data?.map((charge) => (
        <ChargeCard
          key={charge.reference}
          charge={charge}
          open={expandedRef === charge.reference}
          onToggle={() =>
            setExpandedRef(expandedRef === charge.reference ? null : charge.reference)
          }
          refresh={refresh}
          notify={setNotice}
        />
      ))}
      <Card title="Recent payment transactions">
        {history.loading && <p role="status">Loading payment history…</p>}
        {history.error && <p role="alert">{history.error}</p>}
        {history.data?.length === 0 && <p>No recorded payments yet.</p>}
        {history.data?.length > 0 && (
          <div style={{ overflowX: 'auto' }}>
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">Recorded</th>
                  <th scope="col">Patient</th>
                  <th scope="col">Doctor</th>
                  <th scope="col">Method</th>
                  <th scope="col">Amount</th>
                  <th scope="col">Recorded by</th>
                  <th scope="col">Note</th>
                </tr>
              </thead>
              <tbody>
                {history.data.map((p) => (
                  <tr key={p.id}>
                    <td>{new Date(p.recordedUtc).toLocaleString()}</td>
                    <td>{p.patientName}</td>
                    <td>{p.doctorName}</td>
                    <td>{p.method}</td>
                    <td>
                      {p.amount.toFixed(2)} {p.currency}
                    </td>
                    <td>{p.recordedBy}</td>
                    <td>{p.note || '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </section>
  );
}
