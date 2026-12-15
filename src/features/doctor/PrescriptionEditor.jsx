import { useState } from 'react';

const fields = {
  medicationName: 'Medication',
  dosage: 'Dosage',
  frequency: 'Frequency',
  instructions: 'Medication instructions',
};

export default function PrescriptionEditor({ record, save }) {
  const current = record.prescriptions.at(-1);
  const [count, setCount] = useState(current?.items.length || 1);
  const target = { versionId: current?.id || 0, expectedRevision: current?.revision || 0 };
  const canEdit = (!current && record.status === 'Draft') || current?.status === 'Draft';
  function submit(e) {
    e.preventDefault();
    const data = new FormData(e.currentTarget);
    const items = Array.from({ length: count }, (_, i) =>
      Object.fromEntries(Object.keys(fields).map((key) => [key, data.get(key + i)])),
    );
    save('/prescription', { ...target, instructions: data.get('directions'), items }, 'PUT');
  }
  return (
    <section className="d-grid gap-2 pt-2 border-top">
      <h4 className="h6 mb-1">Prescription</h4>
      {record.prescriptions.map((v) => (
        <p className="small mb-1" key={v.id}>
          Version {v.version} · <strong>{v.status}</strong> ·{' '}
          {v.items.map((i) => i.medicationName).join(', ')}
        </p>
      ))}
      {canEdit && (
        <form className="d-grid gap-3" onSubmit={submit}>
          <label className="d-grid gap-1">
            <span className="fw-semibold small">Prescription instructions</span>
            <input
              className="form-control"
              name="directions"
              required
              defaultValue={current?.instructions}
            />
          </label>
          {Array.from({ length: count }, (_, i) => (
            <fieldset className="card p-3 d-grid gap-2" key={i}>
              <legend className="h6 mb-1">Medication {i + 1}</legend>
              <div className="d-flex flex-wrap gap-2">
                {Object.entries(fields).map(([key, label]) => (
                  <label className="d-grid gap-1 flex-grow-1" key={key}>
                    <span className="small fw-semibold">{label}</span>
                    <input
                      className="form-control"
                      name={key + i}
                      required
                      defaultValue={current?.items[i]?.[key]}
                    />
                  </label>
                ))}
              </div>
            </fieldset>
          ))}
          <div className="d-flex flex-wrap gap-2">
            <button
              className="btn btn-outline-secondary btn-sm"
              type="button"
              disabled={count >= 20}
              onClick={() => setCount(count + 1)}
            >
              Add medication
            </button>
            {count > 1 && (
              <button
                className="btn btn-outline-secondary btn-sm"
                type="button"
                onClick={() => setCount(count - 1)}
              >
                Remove last medication
              </button>
            )}
            <button className="btn btn-primary btn-sm" type="submit">
              Save prescription
            </button>
          </div>
        </form>
      )}
      <div className="d-flex flex-wrap gap-2">
        {current?.status === 'Draft' && current.items.length > 0 && (
          <button
            className="btn btn-primary btn-sm"
            onClick={() => save('/prescription/finalize', target)}
            type="button"
          >
            Finalize prescription
          </button>
        )}
        {current?.status === 'Finalized' && record.status === 'Released' && (
          <button
            className="btn btn-primary btn-sm"
            onClick={() => save('/prescription/release', target)}
            type="button"
          >
            Release prescription
          </button>
        )}
        {current?.status === 'Released' && (
          <button
            className="btn btn-outline-secondary btn-sm"
            onClick={() => save('/prescription/supersede', target)}
            type="button"
          >
            Prepare replacement
          </button>
        )}
      </div>
      {['Finalized', 'Released'].includes(current?.status) && (
        <details>
          <summary>Void prescription</summary>
          <form
            className="d-grid gap-2 mt-2"
            onSubmit={(event) => {
              event.preventDefault();
              const reason = new FormData(event.currentTarget).get('reason').trim();
              if (
                reason &&
                window.confirm('Void version ' + current.version + '? This cannot be undone.')
              )
                save('/prescription/void', { ...target, reason });
            }}
          >
            <label>
              Reason for voiding version {current.version}
              <textarea
                className="form-control"
                name="reason"
                maxLength={1000}
                required
                onChange={(event) =>
                  event.target.setCustomValidity(event.target.value.trim() ? '' : 'Enter a reason.')
                }
              />
            </label>
            <button type="submit" className="btn btn-outline-danger">
              Confirm void
            </button>
          </form>
        </details>
      )}
    </section>
  );
}
