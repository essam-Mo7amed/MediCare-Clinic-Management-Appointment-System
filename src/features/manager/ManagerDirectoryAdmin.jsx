import { useEffect, useState } from 'react';
import { Form } from 'react-bootstrap';
import { useAuth } from '@/app/AuthProvider.jsx';
import { Button, Card, EmptyState, FormField, Skeleton, StatusBadge } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import { useResource } from '@/hooks/useResource.js';
import { apiRoutes } from '@/logic/api.js';
import styles from './ManagerDirectoryAdmin.module.css';

const emptySpecialization = { name: '', description: '' };
const emptyDoctor = { displayName: '', city: '', specializationId: '', profileImageKey: '' };

export default function ManagerDirectoryAdmin() {
  const { request } = useAuth();
  const { showToast } = useToast();
  const [revision, refresh] = useState(0);
  const [busy, setBusy] = useState(false);
  const [specializationId, setSpecializationId] = useState(null);
  const [specialization, setSpecialization] = useState(emptySpecialization);
  const [doctorId, setDoctorId] = useState(null);
  const [doctor, setDoctor] = useState(emptyDoctor);
  const specializations = useResource(apiRoutes.specializations.list, request, revision);
  const doctors = useResource(apiRoutes.doctors.list, request, revision);

  useEffect(() => {
    if (specializations.error) showToast(specializations.error, 'error');
  }, [showToast, specializations.error]);

  useEffect(() => {
    if (doctors.error) showToast(doctors.error, 'error');
  }, [doctors.error, showToast]);

  async function saveSpecialization(event) {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    try {
      await request(
        specializationId ? apiRoutes.specializations.update(specializationId) : apiRoutes.specializations.create,
        {
          method: specializationId ? 'PUT' : 'POST',
          body: { name: specialization.name.trim(), description: specialization.description.trim() || null },
        },
      );
      showToast(specializationId ? 'Specialization updated.' : 'Specialization added.', 'success');
      setSpecialization(emptySpecialization);
      setSpecializationId(null);
      refresh((value) => value + 1);
    } catch (error) {
      showToast(error.message, 'error');
    } finally {
      setBusy(false);
    }
  }

  async function deactivateSpecialization(id) {
    if (busy) return;
    setBusy(true);
    try {
      await request(apiRoutes.specializations.deactivate(id), { method: 'PUT' });
      showToast('Specialization deactivated.', 'success');
      if (specializationId === id) {
        setSpecialization(emptySpecialization);
        setSpecializationId(null);
      }
      refresh((value) => value + 1);
    } catch (error) {
      showToast(error.message, 'error');
    } finally {
      setBusy(false);
    }
  }

  async function saveDoctor(event) {
    event.preventDefault();
    if (!doctorId || busy) return;
    setBusy(true);
    try {
      await request(apiRoutes.doctors.update(doctorId), {
        method: 'PUT',
        body: {
          displayName: doctor.displayName.trim(),
          city: doctor.city.trim(),
          specializationId: Number(doctor.specializationId),
          profileImageKey: doctor.profileImageKey.trim() || null,
        },
      });
      showToast('Doctor profile updated.', 'success');
      refresh((value) => value + 1);
    } catch (error) {
      showToast(error.message, 'error');
    } finally {
      setBusy(false);
    }
  }

  async function deactivateDoctor(id) {
    if (busy) return;
    setBusy(true);
    try {
      await request(apiRoutes.doctors.deactivate(id), { method: 'PUT' });
      showToast('Doctor deactivated and removed from public discovery.', 'success');
      setDoctorId(null);
      setDoctor(emptyDoctor);
      refresh((value) => value + 1);
    } catch (error) {
      showToast(error.message, 'error');
    } finally {
      setBusy(false);
    }
  }

  async function selectSpecialization(item) {
    setSpecializationId(item.specializationId);
    try {
      const details = await request(apiRoutes.specializations.detail(item.specializationId));
      setSpecialization({ name: details.name, description: details.description || '' });
    } catch (error) {
      showToast(error.message, 'error');
    }
  }

  function selectDoctor(item) {
    setDoctorId(item.doctorId);
    setDoctor({
      displayName: item.displayName,
      city: item.city || '',
      specializationId: String(
        specializations.data?.find((entry) => entry.name === item.specializationName)?.specializationId || '',
      ),
      profileImageKey: item.profileImageKey || '',
    });
  }

  const hasLoading = specializations.loading || doctors.loading;
  const hasError = specializations.error || doctors.error;

  return (
    <div className={styles.page}>
      <header className={styles.header}>
        <p className={styles.eyebrow}>Clinic directory</p>
        <h2>Specializations &amp; doctor profiles</h2>
        <p>Maintain active specialties and update approved doctor directory information.</p>
      </header>

      <div className={styles.disclosure} role="note">
        Public API listing returns active, approved doctors and active specializations only. The API
        does not expose a reactivation action; deactivated entries cannot be restored here.
      </div>

      {hasError && (
        <div className={styles.error} role="alert">
          {specializations.error || doctors.error}
          <Button onClick={() => refresh((value) => value + 1)}>Retry</Button>
        </div>
      )}

      {hasLoading && <Skeleton lines={4} title />}

      {!hasLoading && (
        <div className={styles.grid}>
          <Card className={styles.panel} title="Specializations">
            {specializations.data?.length ? (
              <ul className={styles.list}>
                {specializations.data.map((item) => (
                  <li className={styles.listItem} key={item.specializationId}>
                    <div className={styles.listCopy}>
                      <strong>{item.name}</strong>
                      <span>{item.description || 'No description provided.'}</span>
                    </div>
                    <div className={styles.actions}>
                      <Button disabled={busy} onClick={() => selectSpecialization(item)}>
                        Edit
                      </Button>
                      <Button
                        disabled={busy}
                        onClick={() => deactivateSpecialization(item.specializationId)}
                        variant="danger"
                      >
                        Deactivate
                      </Button>
                    </div>
                  </li>
                ))}
              </ul>
            ) : (
              <EmptyState
                description="Create an active specialization to classify doctor directory listings."
                title="No active specializations"
              />
            )}
            <form className={styles.form} onSubmit={saveSpecialization}>
              <h3>{specializationId ? 'Edit specialization' : 'Add specialization'}</h3>
              <FormField id="specialization-name" label="Name" required>
                <Form.Control
                  maxLength={100}
                  onChange={(event) => setSpecialization((value) => ({ ...value, name: event.target.value }))}
                  required
                  value={specialization.name}
                />
              </FormField>
              <FormField id="specialization-description" label="Description">
                <Form.Control
                  as="textarea"
                  maxLength={500}
                  onChange={(event) => setSpecialization((value) => ({ ...value, description: event.target.value }))}
                  rows={3}
                  value={specialization.description}
                />
              </FormField>
              <div className={styles.actions}>
                <Button disabled={busy} type="submit" variant="primary">
                  {specializationId ? 'Save changes' : 'Add specialization'}
                </Button>
                {specializationId && (
                  <Button
                    disabled={busy}
                    onClick={() => {
                      setSpecialization(emptySpecialization);
                      setSpecializationId(null);
                    }}
                  >
                    Cancel edit
                  </Button>
                )}
              </div>
            </form>
          </Card>

          <Card className={styles.panel} title="Approved doctors">
            {doctors.data?.length ? (
              <ul className={styles.list}>
                {doctors.data.map((item) => (
                  <li className={styles.listItem} key={item.doctorId}>
                    <div className={styles.listCopy}>
                      <strong>{item.displayName}</strong>
                      <span>{item.specializationName} · {item.city || 'City not set'}</span>
                    </div>
                    <div className={styles.actions}>
                      <StatusBadge status="Approved" />
                      <Button disabled={busy} onClick={() => selectDoctor(item)}>
                        Edit profile
                      </Button>
                      <Button
                        disabled={busy}
                        onClick={() => deactivateDoctor(item.doctorId)}
                        variant="danger"
                      >
                        Deactivate
                      </Button>
                    </div>
                  </li>
                ))}
              </ul>
            ) : (
              <EmptyState
                description="Approved and active doctors will appear here for profile administration."
                title="No active doctors"
              />
            )}
            {doctorId && (
              <form className={styles.form} onSubmit={saveDoctor}>
                <h3>Edit doctor profile</h3>
                <FormField id="doctor-display-name" label="Display name" required>
                  <Form.Control
                    maxLength={100}
                    onChange={(event) => setDoctor((value) => ({ ...value, displayName: event.target.value }))}
                    required
                    value={doctor.displayName}
                  />
                </FormField>
                <FormField id="doctor-city" label="City" required>
                  <Form.Control
                    maxLength={100}
                    onChange={(event) => setDoctor((value) => ({ ...value, city: event.target.value }))}
                    required
                    value={doctor.city}
                  />
                </FormField>
                <FormField id="doctor-specialization" label="Specialization" required>
                  <Form.Select
                    onChange={(event) => setDoctor((value) => ({ ...value, specializationId: event.target.value }))}
                    required
                    value={doctor.specializationId}
                  >
                    <option value="">Choose a specialization</option>
                    {specializations.data?.map((item) => (
                      <option key={item.specializationId} value={item.specializationId}>
                        {item.name}
                      </option>
                    ))}
                  </Form.Select>
                </FormField>
                <FormField id="doctor-profile-image-key" label="Profile image key">
                  <Form.Control
                    maxLength={500}
                    onChange={(event) => setDoctor((value) => ({ ...value, profileImageKey: event.target.value }))}
                    value={doctor.profileImageKey}
                  />
                </FormField>
                <div className={styles.actions}>
                  <Button disabled={busy} type="submit" variant="primary">
                    Save doctor profile
                  </Button>
                  <Button
                    disabled={busy}
                    onClick={() => {
                      setDoctorId(null);
                      setDoctor(emptyDoctor);
                    }}
                  >
                    Cancel edit
                  </Button>
                </div>
              </form>
            )}
          </Card>
        </div>
      )}
    </div>
  );
}
