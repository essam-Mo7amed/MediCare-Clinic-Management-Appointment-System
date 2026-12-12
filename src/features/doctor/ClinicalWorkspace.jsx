import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import PrescriptionEditor from './PrescriptionEditor.jsx';

export default function ClinicalWorkspace({ reference }) {
  const { request } = useAuth();
  const [revision, reload] = useState(0);
  const [message, notify] = useState('');
  const [busy, setBusy] = useState(false);
  const result = useResource('/clinical/visits/' + reference, request, revision);
  if (!result.data) return <p role="status">{result.error || 'Loading clinical record…'}</p>;
  const { visit, record, history } = result.data;
  const base = '/clinical/appointments/' + visit.appointmentId;
  async function save(path, body, method = 'POST') {
    setBusy(true);
    try {
      await request(base + path, { method, body });
      notify('Clinical changes saved.');
      reload((n) => n + 1);
    } catch (error) {
      notify(error.message);
    } finally {
      setBusy(false);
    }
  }
  const version = { expectedVersion: record?.version || 0 };
  const draft = !record || record.status === 'Draft';
  function submit(event) {
    event.preventDefault();
    const values = Object.fromEntries(new FormData(event.currentTarget));
    save(
      '/record',
      {
        ...values,
        ...version,
        followUpUntil: values.followUpUntil ? new Date(values.followUpUntil).toISOString() : null,
      },
      'PUT',
    );
  }
  return (
    <fieldset className="d-grid gap-3" disabled={busy}>
      <legend className="h5 mb-0">Clinical record · {record?.status || 'New'}</legend>
      {message && <p role="status" className="alert alert-info mb-0">{message}</p>}
      {history.length > 0 && (
        <details className="card p-3">
          <summary className="fw-semibold">Released medical history ({history.length})</summary>
          <div className="d-grid gap-2 mt-2">
            {history.map((r) => (
              <p className="mb-0 small" key={r.id}>
                <strong>{r.diagnosis}</strong> · {r.medicalHistory} · Allergies: {r.allergyStatus}{' '}
                {r.allergies}
              </p>
            ))}
          </div>
        </details>
      )}
      <form className="d-grid gap-3" onSubmit={submit}>
        <fieldset className="d-grid gap-2" disabled={!draft}>
          {Object.entries({
            symptoms: 'Symptoms',
            diagnosis: 'Diagnosis',
            treatmentPlan: 'Treatment plan',
            clinicalNotes: 'Internal clinical notes',
            medicalHistory: 'Medical history',
          }).map(([key, label]) => (
            <label className="d-grid gap-1" key={key}>
              <span className="fw-semibold small">{label}</span>
              <textarea
                className="form-control"
                name={key}
                rows={2}
                required={['symptoms', 'diagnosis', 'treatmentPlan'].includes(key)}
                maxLength={12000}
                defaultValue={record?.[key] || ''}
              />
            </label>
          ))}
          <div className="d-flex flex-wrap gap-3">
            <label className="d-grid gap-1">
              <span className="fw-semibold small">Allergy status</span>
              <select
                className="form-select"
                name="allergyStatus"
                defaultValue={record?.allergyStatus || 'Unknown'}
              >
                <option>Unknown</option>
                <option value="NoneKnown">No known allergies</option>
                <option>Reported</option>
              </select>
            </label>
            <label className="d-grid gap-1 flex-grow-1">
              <span className="fw-semibold small">Reported allergies</span>
              <input
                className="form-control"
                name="allergies"
                maxLength={2000}
                defaultValue={record?.allergies || ''}
              />
            </label>
            <label className="d-grid gap-1">
              <span className="fw-semibold small">Recommend follow-up until</span>
              <input
                className="form-control"
                type="date"
                name="followUpUntil"
                defaultValue={record?.followUpUntil?.slice(0, 10)}
              />
            </label>
          </div>
          {draft && (
            <div>
              <button className="btn btn-primary btn-sm" type="submit">
                Save clinical draft
              </button>
            </div>
          )}
        </fieldset>
      </form>
      {record && (
        <div className="d-grid gap-3 pt-2 border-top">
          <div className="d-flex flex-wrap gap-2">
            {record.status === 'Draft' && visit.status === 'Completed' && (
              <button
                className="btn btn-primary btn-sm"
                onClick={() => save('/record/finalize', version)}
                type="button"
              >
                Finalize record
              </button>
            )}
            {record.status === 'Finalized' && (
              <button
                className="btn btn-primary btn-sm"
                onClick={() => save('/record/release', version)}
                type="button"
              >
                Release record
              </button>
            )}
          </div>
          <PrescriptionEditor record={record} save={save} />
          <form
            className="d-flex flex-wrap gap-2 align-items-end pt-2 border-top"
            onSubmit={(e) => {
              e.preventDefault();
              save('/documents', new FormData(e.currentTarget));
            }}
          >
            <label className="d-grid gap-1">
              <span className="fw-semibold small">Clinical attachment</span>
              <input
                className="form-control"
                required
                type="file"
                name="file"
                accept=".png,.jpg,.jpeg,.pdf"
              />
            </label>
            <button className="btn btn-outline-secondary btn-sm" type="submit">
              Upload attachment
            </button>
          </form>
          {record.documents.length > 0 && (
            <div className="d-grid gap-2">
              {record.documents.map((doc) => (
                <div
                  className="d-flex flex-wrap align-items-center justify-content-between gap-2 p-2 border rounded"
                  key={doc.id}
                >
                  <span>
                    {doc.fileName} · <strong>{doc.status}</strong>
                  </span>
                  <div className="d-flex flex-wrap gap-2">
                    {doc.status === 'Private' && record.status === 'Released' && (
                      <button
                        className="btn btn-primary btn-sm"
                        onClick={() => save('/documents/' + doc.id + '/release')}
                        type="button"
                      >
                        Release attachment
                      </button>
                    )}
                    {doc.status !== 'Withdrawn' && (
                      <button
                        className="btn btn-outline-secondary btn-sm"
                        onClick={() => save('/documents/' + doc.id + '/withdraw')}
                        type="button"
                      >
                        Withdraw attachment
                      </button>
                    )}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}
    </fieldset>
  );
}
