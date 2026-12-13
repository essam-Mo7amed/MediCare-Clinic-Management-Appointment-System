import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Button, Card } from '@/components/ui/index.js';
import styles from './ManagerReports.module.css';

export default function ManagerReports() {
  const { request } = useAuth();
  const [kind, setKind] = useState('appointments');
  const [fromInput, setFromInput] = useState('');
  const [untilInput, setUntilInput] = useState('');
  const [applied, setApplied] = useState({ from: '', until: '' });
  const [revision, setRevision] = useState(0);
  const [message, setMessage] = useState('');
  const [exportError, setExportError] = useState('');
  const [busy, setBusy] = useState(false);

  const params = new URLSearchParams();
  if (applied.from) params.set('from', applied.from);
  if (applied.until) params.set('until', applied.until);
  const query = params.toString();

  const report = useResource(
    '/Manager/reports/' + kind + (query ? '?' + query : ''),
    request,
    revision,
  );
  const data = report.data;

  function applyFilters(e) {
    e.preventDefault();
    setApplied({ from: fromInput, until: untilInput });
    setRevision((r) => r + 1);
  }

  async function download(format) {
    if (busy) return;
    setBusy(true);
    setMessage('');
    setExportError('');
    const exportParams = new URLSearchParams({ format });
    const f = fromInput || data?.fromDate;
    const u = untilInput || data?.untilDate;
    if (f) exportParams.set('from', f);
    if (u) exportParams.set('until', u);
    const fileName = `${kind}-${(f || 'report').replaceAll('-', '')}-${(u || 'report').replaceAll('-', '')}.${format}`;
    try {
      const blob = await request(`/Manager/reports/${kind}/export?${exportParams.toString()}`, {
        download: true,
      });
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = fileName;
      anchor.click();
      setTimeout(() => URL.revokeObjectURL(url), 30000);
      setMessage(`Exported ${fileName}.`);
    } catch (err) {
      setExportError(err.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Reports and exports</p>
        <h2>Clinic activity and payment reports</h2>
        <span>Generated directly from persisted operational and payment records.</span>
      </section>

      <Card className={styles.filters} title="Report filters">
        <form className="d-flex flex-wrap gap-3 align-items-end" onSubmit={applyFilters}>
          <label>
            Report type{' '}
            <select value={kind} onChange={(e) => setKind(e.target.value)}>
              <option value="appointments">Appointment activity</option>
              <option value="payments">Payments and revenue</option>
            </select>
          </label>
          <label>
            From date{' '}
            <input
              type="date"
              value={fromInput || data?.fromDate || ''}
              onChange={(e) => setFromInput(e.target.value)}
            />
          </label>
          <label>
            Until date{' '}
            <input
              type="date"
              value={untilInput || data?.untilDate || ''}
              onChange={(e) => setUntilInput(e.target.value)}
            />
          </label>
          <Button type="submit" variant="primary">
            Apply filters
          </Button>
        </form>
      </Card>

      {message && <p role="status">{message}</p>}
      {(exportError || report.error) && <p role="alert">{exportError || report.error}</p>}
      {report.loading && <p role="status">Loading report…</p>}

      {data && (
        <Card className={styles.report} title={`${kind === 'appointments' ? 'Appointment activity' : 'Payments and revenue'} (${data.fromDate} – ${data.untilDate})`}>
          <div className={styles.actions + ' mb-3'}>
            <Button disabled={busy} onClick={() => download('pdf')} variant="primary">
              Export PDF
            </Button>
            <Button disabled={busy} onClick={() => download('xlsx')} variant="secondary">
              Export Excel
            </Button>
          </div>
          {data.rows.length === 0 ? (
            <p>No records in the selected date range.</p>
          ) : (
            <div style={{ overflowX: 'auto' }}>
              <table className="table">
                <thead>
                  {kind === 'appointments' ? (
                    <tr>
                      <th scope="col">Local time</th>
                      <th scope="col">Reference</th>
                      <th scope="col">Patient</th>
                      <th scope="col">Doctor</th>
                      <th scope="col">Type</th>
                      <th scope="col">Status</th>
                      <th scope="col">Agreed fee</th>
                    </tr>
                  ) : (
                    <tr>
                      <th scope="col">Recorded</th>
                      <th scope="col">Reference</th>
                      <th scope="col">Patient</th>
                      <th scope="col">Doctor</th>
                      <th scope="col">Method</th>
                      <th scope="col">Amount</th>
                      <th scope="col">Recorded by</th>
                      <th scope="col">Note</th>
                    </tr>
                  )}
                </thead>
                <tbody>
                  {kind === 'appointments'
                    ? data.rows.map((r, i) => (
                        <tr key={(r.reference || 'legacy') + '-' + i}>
                          <td>{r.localStart.replace('T', ' ').slice(0, 16)}</td>
                          <td>{r.reference || 'Legacy'}</td>
                          <td>{r.patientName}</td>
                          <td>{r.doctorName}</td>
                          <td>{r.typeName}</td>
                          <td>{r.status}</td>
                          <td>
                            {r.agreedFee != null ? `${r.agreedFee.toFixed(2)} ${r.currency}` : 'N/A'}
                          </td>
                        </tr>
                      ))
                    : data.rows.map((r) => (
                        <tr key={r.paymentId}>
                          <td>{r.localRecorded.replace('T', ' ').slice(0, 16)}</td>
                          <td>{r.appointmentReference}</td>
                          <td>{r.patientName}</td>
                          <td>{r.doctorName}</td>
                          <td>{r.method}</td>
                          <td>
                            {r.amount.toFixed(2)} {r.currency}
                          </td>
                          <td>{r.recordedBy}</td>
                          <td>{r.note || '—'}</td>
                        </tr>
                      ))}
                </tbody>
              </table>
            </div>
          )}
        </Card>
      )}
    </div>
  );
}
