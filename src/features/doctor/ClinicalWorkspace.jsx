import { useCallback, useEffect, useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { useToast } from '@/hooks/useToast.js';
import { Skeleton } from '@/components/ui/index.js';
import { apiRoutes } from '@/logic/api.js';
import ClinicalNoteEditor from './ClinicalNoteEditor.jsx';
import PrescriptionEditor from './PrescriptionEditor.jsx';

export default function ClinicalWorkspace({ reference }) {
  const { request } = useAuth();
  const { showToast } = useToast();
  const [revision, reload] = useState(0);
  const [message, notify] = useState('');
  const [busy, setBusy] = useState(false);
  const result = useResource('/clinical/visits/' + reference, request, revision);
  const visit = result.data?.visit;
  const optionalRecordRequest = useCallback(
    async (path, options) => {
      try {
        return await request(path, options);
      } catch (error) {
        if (error.status === 404) return null;
        throw error;
      }
    },
    [request],
  );
  const recordResult = useResource(
    visit ? apiRoutes.appointments.record(visit.appointmentId) : null,
    optionalRecordRequest,
    revision,
  );
  const historyResult = useResource(
    visit ? '/clinical/patients/' + visit.patientId + '/history' : null,
    request,
    revision,
  );
  useEffect(() => {
    if (result.error) showToast(result.error, 'error');
    if (recordResult.error) showToast(recordResult.error, 'error');
    if (historyResult.error) showToast(historyResult.error, 'error');
  }, [historyResult.error, recordResult.error, result.error, showToast]);
  if (!result.data) return result.loading ? <Skeleton lines={5} title /> : <p role="alert">{result.error}</p>;
  const record = recordResult.data ?? result.data.record;
  const history = historyResult.data ?? result.data.history;
  const base = '/clinical/appointments/' + visit.appointmentId;
  async function save(path, body, method = 'POST') {
    setBusy(true);
    try {
      await request(base + path, { method, body });
      notify('Clinical changes saved.');
      reload((n) => n + 1);
    } catch (error) {
      notify(error.message);
      return error.message;
    } finally {
      setBusy(false);
    }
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
                <strong>{r.diagnosis}</strong> · {r.treatmentNotes}
              </p>
            ))}
          </div>
        </details>
      )}
      <ClinicalNoteEditor record={record} visit={visit} save={save} busy={busy} />
      {record && (
        <div className="d-grid gap-3 pt-2 border-top">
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
