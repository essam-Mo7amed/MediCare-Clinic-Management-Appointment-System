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
};
