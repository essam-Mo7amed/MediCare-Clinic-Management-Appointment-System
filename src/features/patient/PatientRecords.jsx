import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import PrescriptionPrintDialog from './PrescriptionPrintDialog.jsx';

export default function PatientRecords() {
  const { request } = useAuth();
  const result = useResource('/clinical/patients/me/records', request);
  const [print, setPrint] = useState(null);
  const [message, notify] = useState('');
  async function download(doc) {
    try {
      const blob = await request('/clinical/documents/' + doc.id + '/download', { download: true });
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = doc.fileName;
      anchor.click();
      setTimeout(() => URL.revokeObjectURL(url), 30000);
    } catch (error) { notify(error.message); }
  }
  async function preview(id) {
    try { setPrint(await request('/clinical/prescriptions/' + id + '/print')); }
    catch (error) { notify(error.message); }
  }
  return (
    <section className="d-grid gap-3">
      <div>
        <h2 className="mb-1">Released medical records</h2>
        <p className="text-muted mb-0">
          Released consultation summaries, allergies, prescriptions, and private downloads.
        </p>
      </div>
      {(result.error || message || result.loading) && (
        <p role="status" className="mb-0">
          {result.error || message || 'Loading records…'}
        </p>
      )}
      {result.data?.length === 0 && (
        <p className="card p-3 mb-0">No released medical records.</p>
      )}
      {result.data?.map((record) => (
        <article className="card p-3 d-grid gap-2" key={record.id}>
          <h3 className="h5 mb-0">{record.diagnosis}</h3>
          <p className="mb-0">
            <strong>Symptoms:</strong> {record.symptoms}
          </p>
          <p className="mb-0">
            <strong>Treatment plan:</strong> {record.treatmentPlan}
          </p>
          <p className="mb-0">
            <strong>Allergies:</strong> {record.allergyStatus} {record.allergies}
          </p>
          <p className="mb-0">
            <strong>History:</strong> {record.medicalHistory}
          </p>
          {record.followUpUntil && (
            <p className="mb-0">
              <strong>Follow-up recommended by:</strong>{' '}
              {new Date(record.followUpUntil).toLocaleDateString()}
            </p>
          )}
          {record.amendments.map((a) => (
            <p className="small text-muted mb-0" key={a.version}>
              Amendment {a.version}: {a.reason} · {a.symptoms} · {a.diagnosis} · {a.treatmentNotes}
            </p>
          ))}
          <div className="d-flex flex-wrap gap-2 mt-1">
            {record.prescriptions.map((v) => (
              <button
                className="btn btn-primary btn-sm"
                key={v.id}
                onClick={() => preview(v.id)}
                type="button"
              >
                Print prescription {v.version} · {v.status}
              </button>
            ))}
            {record.documents.map((d) => (
              <button
                className="btn btn-outline-secondary btn-sm"
                key={d.id}
                onClick={() => download(d)}
                type="button"
              >
                Download {d.fileName}
              </button>
            ))}
          </div>
        </article>
      ))}
      <PrescriptionPrintDialog show={Boolean(print)} data={print} onHide={() => setPrint(null)} />
    </section>
  );
}
