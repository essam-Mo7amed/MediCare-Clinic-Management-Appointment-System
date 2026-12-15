import { useEffect, useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { Button, Card, EmptyState, Skeleton, StatusBadge } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import { useResource } from '@/hooks/useResource.js';
import styles from './PatientRecordsHub.module.css';

export default function PatientRecordsHub() {
  const { request } = useAuth();
  const { showToast } = useToast();
  const [revision, refresh] = useState(0);
  const [selectedAppointment, setSelectedAppointment] = useState(null);
  const [printRecord, setPrintRecord] = useState(null);
  const [busyDocument, setBusyDocument] = useState(null);
  const records = useResource('/clinical/patients/me/records', request, revision);
  const prescriptions = useResource('/clinical/patients/me/prescriptions', request, revision);
  const detail = useResource(
    selectedAppointment ? `/clinical/patients/me/records/${selectedAppointment}` : null,
    request,
    revision,
  );

  useEffect(() => {
    if (records.error) showToast(records.error, 'error');
  }, [records.error, showToast]);

  useEffect(() => {
    if (prescriptions.error) showToast(prescriptions.error, 'error');
  }, [prescriptions.error, showToast]);

  async function downloadDocument(document) {
    if (busyDocument) return;
    setBusyDocument(document.id);
    try {
      const blob = await request(`/clinical/documents/${document.id}/download`, { download: true });
      const url = URL.createObjectURL(blob);
      const anchor = window.document.createElement('a');
      anchor.href = url;
      anchor.download = document.fileName;
      anchor.click();
      URL.revokeObjectURL(url);
      showToast('Document download started.', 'success');
    } catch (error) {
      showToast(error.message, 'error');
    } finally {
      setBusyDocument(null);
    }
  }

  async function loadPrescription(versionId) {
    try {
      setPrintRecord(await request(`/clinical/prescriptions/${versionId}/print`));
    } catch (error) {
      showToast(error.message, 'error');
    }
  }

  const hasRecords = records.data?.length > 0;
  const hasPrescriptions = prescriptions.data?.length > 0;

  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <p className={styles.eyebrow}>Your care</p>
        <h2>My records</h2>
        <p>Released clinical records and prescriptions linked to your account.</p>
      </header>

      {(records.loading || prescriptions.loading) && <Skeleton lines={5} title />}
      {(records.error || prescriptions.error) && (
        <div className={styles.error} role="alert">
          {records.error || prescriptions.error}
          <Button onClick={() => refresh((value) => value + 1)}>Retry</Button>
        </div>
      )}

      {!records.loading && !prescriptions.loading && !hasRecords && !hasPrescriptions && (
        <EmptyState
          description="Released records and prescriptions will appear here when available."
          title="No released records yet"
        />
      )}

      {hasRecords && (
        <section aria-labelledby="released-records-title" className={styles.section}>
          <h3 id="released-records-title">Released records</h3>
          <div className={styles.grid}>
            {records.data.map((record) => (
              <Card className={styles.record} key={record.id}>
                <div className={styles.recordHeader}>
                  <div>
                    <p className={styles.recordDate}>
                      {record.releasedUtc ? new Date(record.releasedUtc).toLocaleDateString() : 'Released record'}
                    </p>
                    <h4>{record.diagnosis || 'Clinical visit'}</h4>
                  </div>
                  <StatusBadge status={record.status} />
                </div>
                <p>{record.symptoms || 'No symptoms recorded.'}</p>
                {record.treatmentNotes && <p>{record.treatmentNotes}</p>}
                <div className={styles.actions}>
                  <Button
                    aria-expanded={selectedAppointment === record.appointmentId}
                    onClick={() => setSelectedAppointment(
                      selectedAppointment === record.appointmentId ? null : record.appointmentId,
                    )}
                  >
                    {selectedAppointment === record.appointmentId ? 'Hide details' : 'View full record'}
                  </Button>
                  {record.documents?.map((document) => (
                    <Button
                      disabled={busyDocument === document.id}
                      key={document.id}
                      onClick={() => downloadDocument(document)}
                    >
                      {busyDocument === document.id ? 'Preparing…' : `Download ${document.fileName}`}
                    </Button>
                  ))}
                </div>
                {selectedAppointment === record.appointmentId && (
                  <RecordDetail result={detail} />
                )}
              </Card>
            ))}
          </div>
        </section>
      )}

      {hasPrescriptions && (
        <section aria-labelledby="released-prescriptions-title" className={styles.section}>
          <h3 id="released-prescriptions-title">Prescription history</h3>
          <div className={styles.grid}>
            {prescriptions.data.map((prescription) => (
              <Card className={styles.record} key={prescription.id}>
                <div className={styles.recordHeader}>
                  <div>
                    <p className={styles.recordDate}>Version {prescription.version}</p>
                    <h4>{prescription.doctorName || 'Clinic prescription'}</h4>
                  </div>
                  <StatusBadge status={prescription.status} />
                </div>
                {prescription.instructions && <p>{prescription.instructions}</p>}
                <Button onClick={() => loadPrescription(prescription.id)}>Open print view</Button>
              </Card>
            ))}
          </div>
        </section>
      )}

      {printRecord && (
        <div aria-label="Prescription print preview" className={styles.printPreview} role="dialog">
          <div className={styles.printActions}>
            <Button onClick={() => window.print()} variant="primary">Print prescription</Button>
            <Button onClick={() => setPrintRecord(null)}>Close preview</Button>
          </div>
          <article className={`prescription-print-sheet ${styles.printSheet}`}>
            <header>
              <p>MediCare Clinic</p>
              <h2>Prescription · version {printRecord.version}</h2>
            </header>
            <dl className={styles.patientDetails}>
              <div><dt>Patient</dt><dd>{printRecord.patientName || 'Patient'}</dd></div>
              <div><dt>Doctor</dt><dd>{printRecord.doctorName || 'Clinic doctor'}</dd></div>
              <div><dt>Status</dt><dd>{printRecord.status}</dd></div>
              <div><dt>Issued</dt><dd>{printRecord.releasedUtc ? new Date(printRecord.releasedUtc).toLocaleDateString() : '—'}</dd></div>
            </dl>
            {printRecord.instructions && <p>{printRecord.instructions}</p>}
            <ol className={styles.medications}>
              {printRecord.items?.map((item, index) => (
                <li key={`${item.medicationName}-${index}`}>
                  <strong>{item.medicationName}</strong>
                  <span>{item.dosage} · {item.frequency}</span>
                  {item.instructions && <span>{item.instructions}</span>}
                </li>
              ))}
            </ol>
          </article>
        </div>
      )}
    </div>
  );
}

function RecordDetail({ result }) {
  if (result.loading) return <Skeleton lines={3} />;
  if (result.error) return <p className={styles.error} role="alert">{result.error}</p>;
  if (!result.data) return <EmptyState description="This record is not available." title="Record not found" />;

  const record = result.data;
  return (
    <div className={styles.detail}>
      <h4>Full released record</h4>
      <p><strong>Symptoms:</strong> {record.symptoms || 'Not recorded'}</p>
      <p><strong>Diagnosis:</strong> {record.diagnosis || 'Not recorded'}</p>
      <p><strong>Treatment:</strong> {record.treatmentNotes || 'Not recorded'}</p>
      {record.amendments?.length > 0 && (
        <div>
          <strong>Amendments</strong>
          <ol>
            {record.amendments.map((amendment) => (
              <li key={amendment.version}>
                Version {amendment.version} · {amendment.reason}
              </li>
            ))}
          </ol>
        </div>
      )}
    </div>
  );
}
