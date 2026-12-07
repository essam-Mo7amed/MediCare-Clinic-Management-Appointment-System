import { useMemo, useState } from 'react';
import { Form } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button, EmptyState } from '@/components/ui/index.js';
import DoctorCard from './DoctorCard.jsx';
import styles from './DoctorDirectory.module.css';

export default function DoctorDirectory({ onChooseDoctor }) {
  const { data } = useDemo();
  const [specialization, setSpecialization] = useState('all');
  const [availability, setAvailability] = useState('any');
  const [slotByDoctor, setSlotByDoctor] = useState({});
  const specializations = [...new Set(data.doctors.map((doctor) => doctor.specialization))];
  const doctors = useMemo(
    () =>
      data.doctors.filter((doctor) => {
        const matchesSpecialization =
          specialization === 'all' || doctor.specialization === specialization;
        const matchesAvailability = availability !== 'with-slots' || doctor.slots.length > 0;
        return matchesSpecialization && matchesAvailability;
      }),
    [availability, data.doctors, specialization],
  );

  function selectSlot(doctorName, slot) {
    setSlotByDoctor((current) => ({ ...current, [doctorName]: slot }));
  }

  return (
    <div className={styles.page}>
      <section aria-labelledby="directory-title" className={styles.intro}>
        <p>Find care</p>
        <h2 id="directory-title">A good next step starts with the right doctor.</h2>
        <span>Explore synthetic profiles and example availability at one clinic.</span>
      </section>
      <section aria-label="Doctor filters" className={styles.filters}>
        <Form.Group controlId="doctor-specialization" className={styles.filter}>
          <Form.Label>Specialization</Form.Label>
          <Form.Select
            onChange={(event) => setSpecialization(event.target.value)}
            value={specialization}
          >
            <option value="all">All specializations</option>
            {specializations.map((item) => (
              <option key={item} value={item}>
                {item}
              </option>
            ))}
          </Form.Select>
        </Form.Group>
        <Form.Group controlId="doctor-availability" className={styles.filter}>
          <Form.Label>Availability</Form.Label>
          <Form.Select
            onChange={(event) => setAvailability(event.target.value)}
            value={availability}
          >
            <option value="any">All profiles</option>
            <option value="with-slots">Profiles with example times</option>
          </Form.Select>
        </Form.Group>
        <Button
          onClick={() => {
            setSpecialization('all');
            setAvailability('any');
          }}
          variant="secondary"
        >
          Clear filters
        </Button>
      </section>
      {doctors.length ? (
        <div className={styles.grid}>
          {doctors.map((doctor) => (
            <DoctorCard
              doctor={doctor}
              key={doctor.name}
              onBook={() =>
                onChooseDoctor(doctor, slotByDoctor[doctor.name] ?? doctor.slots[0] ?? '')
              }
              onSelectSlot={(slot) => selectSlot(doctor.name, slot)}
              selectedSlot={slotByDoctor[doctor.name] ?? doctor.slots[0] ?? ''}
            />
          ))}
        </div>
      ) : (
        <EmptyState
          description="Try another specialization to see the available examples."
          title="No doctors match these filters"
        />
      )}
    </div>
  );
}
