import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Card, Button } from '@/components/ui/index.js';

export default function DirectoryAdmin() {
  const { request } = useAuth();
  const [revision, refresh] = useState(0);
  const specialties = useResource('/Specializations', request, revision);
  const doctors = useResource('/Doctors', request, revision);
  const [message, notify] = useState('');
  const [error, fail] = useState('');
  const [busy, setBusy] = useState(false);
  const [selected, setSelected] = useState('');
  const [doctorId, setDoctorId] = useState('');
  const specialty = specialties.data?.find((item) => String(item.specializationId) === selected);
  const doctor = doctors.data?.find((item) => String(item.doctorId) === doctorId);
  async function save(path, method, body) {
    if (busy) return;
    setBusy(true);
    notify('');
    fail('');
    try {
      await request(path, { method, body });
      setSelected('');
      setDoctorId('');
      refresh((value) => value + 1);
      notify('Directory updated.');
    } catch (e) {
      fail(e.message);
    } finally {
      setBusy(false);
    }
  }
  function deactivate(path, name) {
    if (
      window.confirm(
        'Deactivate ' +
          name +
          '? This removes the listing from public search. This screen cannot restore it.',
      )
    )
      save(path + '/deactivate', 'PUT');
  }
  function submitSpecialty(event) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const name = data.get('name').trim();
    if (!name) return fail('Enter a specialty name.');
    save('/Specializations' + (selected ? '/' + selected : ''), selected ? 'PUT' : 'POST', {
      name,
      description: data.get('description').trim(),
    });
  }
  function submitDoctor(event) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const displayName = data.get('displayName').trim(),
      city = data.get('city').trim();
    if (!displayName || !city) return fail('Enter the doctor name and city.');
    save('/Doctors/' + doctorId, 'PUT', {
      displayName,
      city,
      specializationId: Number(data.get('specializationId')),
      profileImageKey: doctor.profileImageKey,
    });
  }
  const problem = error || doctors.error || specialties.error;
  return (
    <div className="d-grid gap-3">
      {problem && <p role="alert">{problem}</p>}
      {message && <p role="status">{message}</p>}
      {specialties.loading || doctors.loading ? (
        <p role="status">Loading directory…</p>
      ) : (
        specialties.data &&
        doctors.data && (
          <fieldset disabled={busy} className="row g-3">
            <div className="col-xl-6">
              <Card title="Specialties">
                <label className="d-grid gap-1">
                  Active specialty
                  <select value={selected} onChange={(e) => setSelected(e.target.value)}>
                    <option value="">Create a specialty</option>
                    {specialties.data.map((item) => (
                      <option key={item.specializationId} value={item.specializationId}>
                        {item.name}
                      </option>
                    ))}
                  </select>
                </label>
                <form key={selected} className="d-grid gap-3 mt-3" onSubmit={submitSpecialty}>
                  <label>
                    Specialty name
                    <input
                      className="form-control"
                      name="name"
                      required
                      maxLength={100}
                      defaultValue={specialty?.name}
                    />
                  </label>
                  <label>
                    Description
                    <textarea
                      className="form-control"
                      name="description"
                      rows={3}
                      maxLength={500}
                      defaultValue={specialty?.description}
                    />
                  </label>
                  <div className="d-flex flex-wrap gap-2">
                    <Button type="submit" variant="primary">
                      {specialty ? 'Save specialty' : 'Create specialty'}
                    </Button>
                    {specialty && (
                      <Button
                        variant="danger"
                        disabled={doctors.data.some((d) => d.specializationName === specialty.name)}
                        onClick={() => deactivate('/Specializations/' + selected, specialty.name)}
                      >
                        Deactivate specialty
                      </Button>
                    )}
                  </div>
                  {specialty &&
                    doctors.data.some((d) => d.specializationName === specialty.name) && (
                      <small>Reassign listed doctors before deactivating this specialty.</small>
                    )}
                </form>
              </Card>
            </div>
            <div className="col-xl-6">
              <Card title="Approved doctors">
                <label className="d-grid gap-1">
                  Doctor profile
                  <select value={doctorId} onChange={(e) => setDoctorId(e.target.value)}>
                    <option value="">Choose a doctor</option>
                    {doctors.data.map((d) => (
                      <option key={d.doctorId} value={d.doctorId}>
                        {d.displayName} · {d.specializationName}
                      </option>
                    ))}
                  </select>
                </label>
                {!doctors.data.length && <p>Approve a doctor in Settings &amp; staff first.</p>}
                {doctor && (
                  <form key={doctorId} onSubmit={submitDoctor} className="d-grid gap-3 mt-3">
                    <label>
                      Display name
                      <input
                        className="form-control"
                        name="displayName"
                        maxLength={100}
                        defaultValue={doctor.displayName}
                        required
                      />
                    </label>
                    <label>
                      City
                      <input
                        className="form-control"
                        name="city"
                        maxLength={100}
                        defaultValue={doctor.city}
                        required
                      />
                    </label>
                    <label>
                      Specialty
                      <select
                        className="form-select"
                        name="specializationId"
                        required
                        defaultValue={
                          specialties.data.find((s) => s.name === doctor.specializationName)
                            ?.specializationId ?? ''
                        }
                      >
                        <option value="">Choose a specialty</option>
                        {specialties.data.map((s) => (
                          <option key={s.specializationId} value={s.specializationId}>
                            {s.name}
                          </option>
                        ))}
                      </select>
                    </label>
                    <div className="d-flex flex-wrap gap-2">
                      <Button type="submit" variant="primary">
                        Save doctor
                      </Button>
                      <Button
                        variant="danger"
                        onClick={() =>
                          deactivate(
                            '/Doctors/' + doctorId,
                            doctor.displayName + ' and their login',
                          )
                        }
                      >
                        Deactivate doctor
                      </Button>
                    </div>
                  </form>
                )}
              </Card>
            </div>
          </fieldset>
        )
      )}
    </div>
  );
}
