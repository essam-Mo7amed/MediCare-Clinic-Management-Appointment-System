import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Card, MetricTile } from '@/components/ui/index.js';

export default function PatientBilling() {
  const { request } = useAuth();
  const overview = useResource('/finance/mine', request);
  const data = overview.data;

  return (
    <section className="d-grid gap-3">
      <h2>My billing and payments</h2>
      {overview.loading && <p role="status">Loading billing summary…</p>}
      {overview.error && <p role="alert">{overview.error}</p>}
      {data && (
        <>
          <div className="d-flex flex-wrap gap-3">
            <MetricTile
              detail="Agreed fees for completed consultations"
              label="Total charged"
              value={`${data.totalCharged.toFixed(2)} ${data.currency}`}
            />
            <MetricTile
              detail="Confirmed clinic payments"
              label="Total paid"
              value={`${data.totalPaid.toFixed(2)} ${data.currency}`}
            />
            <MetricTile
              detail="Remaining balance due"
              label="Outstanding balance"
              value={`${data.totalOutstanding.toFixed(2)} ${data.currency}`}
            />
          </div>
          {data.charges.length === 0 && <p>No completed appointment charges recorded.</p>}
          {data.charges.map(({ charge, payments }) => (
            <Card key={charge.reference}>
              <h3>
                {charge.doctorName} · {charge.typeName} · {charge.paymentStatus}
              </h3>
              <p>
                Appointment {charge.reference} · {charge.localStart.replace('T', ' ').slice(0, 16)}
              </p>
              <p>
                Agreed fee {charge.fee.toFixed(2)} {charge.currency} · Paid{' '}
                {charge.totalPaid.toFixed(2)} {charge.currency} · Outstanding{' '}
                {charge.outstandingBalance.toFixed(2)} {charge.currency}
              </p>
              {payments.length === 0 ? (
                <p>No payments recorded yet.</p>
              ) : (
                <ol>
                  {payments.map((p) => (
                    <li key={p.id}>
                      {p.amount.toFixed(2)} {p.currency} · {p.method} ·{' '}
                      {new Date(p.recordedUtc).toLocaleString()}
                      {p.note ? ` · ${p.note}` : ''}
                    </li>
                  ))}
                </ol>
              )}
            </Card>
          ))}
        </>
      )}
    </section>
  );
}
