export const demoData = {
  doctors: [
    {
      name: 'Dr. Yasmine Karim',
      specialization: 'Cardiology',
      types: 'Consultation · Follow-up',
      fee: 500,
      followupFee: 300,
      slots: ['Sun 10:30', 'Mon 11:00', 'Tue 09:30'],
    },
    {
      name: 'Dr. Ahmed Ali',
      specialization: 'Dermatology',
      types: 'Consultation',
      fee: 400,
      slots: ['Sun 11:15', 'Tue 10:00', 'Wed 12:00'],
    },
    {
      name: 'Doctor profile placeholder',
      specialization: 'Specialization to be configured',
      types: 'Consultation',
      fee: null,
      slots: [],
    },
  ],
  appointments: [
    {
      ref: 'DEMO-24091',
      patient: 'Mariam Hassan',
      doctor: 'Dr. Yasmine Karim',
      type: 'Consultation',
      start: 'Sun 10:30',
      end: '11:00',
      status: 'Confirmed',
      fee: 500,
    },
    {
      ref: 'DEMO-24104',
      patient: 'Omar Ali',
      doctor: 'Dr. Ahmed Ali',
      type: 'Consultation',
      start: 'Sun 11:15',
      end: '11:45',
      status: 'Confirmed',
      fee: 400,
    },
    {
      ref: 'DEMO-24108',
      patient: 'Salma Youssef',
      doctor: 'Dr. Yasmine Karim',
      type: 'Follow-up',
      start: 'Sun 11:00',
      end: '11:15',
      status: 'Checked in',
      fee: 300,
    },
  ],
  inbox: [
    {
      title: 'Appointment confirmed',
      detail: 'DEMO-24091 · Inbox item is simulated; no message was sent.',
      state: 'Queued · simulated',
    },
    {
      title: 'External delivery failure example',
      detail: 'Failure is visible to responsible staff; the appointment remains unchanged.',
      state: 'Failed · simulated',
    },
    {
      title: 'Schedule review',
      detail: 'Review the affected appointment list before deciding.',
      state: 'Unread · simulated',
    },
  ],
  contacts: [
    {
      patient: 'Mariam Hassan',
      original: 'DEMO-24091 · clinic cancellation example',
      status: 'Awaiting contact',
      attempts: 'No attempts recorded',
    },
  ],
  visits: [
    {
      appointmentRef: 'DEMO-24108',
      status: 'Checked in',
      scheduledStart: 'Sun 11:00',
      actualArrival: '10:24',
      actualStart: null,
      actualEnd: null,
    },
  ],
  clinicalRecords: [],
  followups: [],
  reports: {
    current: {
      all: {
        rows: [
          { measure: 'Patient-requested cancellation', numerator: 7, denominator: 198 },
          { measure: 'Clinic cancellation', numerator: 4, denominator: 198 },
          { measure: 'No-show', numerator: 0, denominator: 0 },
        ],
        chart: [
          { label: 'Completed', count: 18, barWidth: 86 },
          { label: 'No-show', count: 2, barWidth: 18 },
          { label: 'Clinic cancelled', count: 1, barWidth: 10 },
        ],
      },
      Cardiology: {
        rows: [
          { measure: 'Patient-requested cancellation', numerator: 4, denominator: 95 },
          { measure: 'Clinic cancellation', numerator: 2, denominator: 95 },
          { measure: 'No-show', numerator: 0, denominator: 0 },
        ],
        chart: [
          { label: 'Completed', count: 9, barWidth: 75 },
          { label: 'No-show', count: 1, barWidth: 12 },
          { label: 'Clinic cancelled', count: 1, barWidth: 10 },
        ],
      },
      Dermatology: {
        rows: [
          { measure: 'Patient-requested cancellation', numerator: 3, denominator: 103 },
          { measure: 'Clinic cancellation', numerator: 2, denominator: 103 },
          { measure: 'No-show', numerator: 0, denominator: 0 },
        ],
        chart: [
          { label: 'Completed', count: 9, barWidth: 79 },
          { label: 'No-show', count: 1, barWidth: 12 },
          { label: 'Clinic cancelled', count: 0, barWidth: 8 },
        ],
      },
    },
    previous: {
      all: {
        rows: [
          { measure: 'Patient-requested cancellation', numerator: 8, denominator: 204 },
          { measure: 'Clinic cancellation', numerator: 3, denominator: 204 },
          { measure: 'No-show', numerator: 2, denominator: 204 },
        ],
        chart: [
          { label: 'Completed', count: 17, barWidth: 81 },
          { label: 'No-show', count: 2, barWidth: 18 },
          { label: 'Clinic cancelled', count: 3, barWidth: 22 },
        ],
      },
      Cardiology: {
        rows: [
          { measure: 'Patient-requested cancellation', numerator: 5, denominator: 101 },
          { measure: 'Clinic cancellation', numerator: 1, denominator: 101 },
          { measure: 'No-show', numerator: 1, denominator: 101 },
        ],
        chart: [
          { label: 'Completed', count: 8, barWidth: 70 },
          { label: 'No-show', count: 1, barWidth: 12 },
          { label: 'Clinic cancelled', count: 1, barWidth: 10 },
        ],
      },
      Dermatology: {
        rows: [
          { measure: 'Patient-requested cancellation', numerator: 3, denominator: 103 },
          { measure: 'Clinic cancellation', numerator: 2, denominator: 103 },
          { measure: 'No-show', numerator: 1, denominator: 103 },
        ],
        chart: [
          { label: 'Completed', count: 9, barWidth: 79 },
          { label: 'No-show', count: 1, barWidth: 12 },
          { label: 'Clinic cancelled', count: 2, barWidth: 18 },
        ],
      },
    },
  },
  finance: {
    scheduledFee: 500,
    charge: 500,
    collection: 300,
    refund: 100,
    collections: [{ amount: 300, method: 'Manual example', occurredAt: 'Example date' }],
    refunds: [{ amount: 100, reason: 'Synthetic example', occurredAt: 'Example date' }],
  },
};
