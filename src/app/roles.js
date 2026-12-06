export const roles = [
  {
    id: 'patient',
    label: 'Patient',
    description: 'Find care and appointments.',
    firstPage: 'home',
    navigation: [
      { id: 'home', label: 'Overview', icon: 'House' },
      { id: 'access', label: 'Access & identity', icon: 'KeyRound' },
      { id: 'directory', label: 'Find a doctor', icon: 'Search' },
      { id: 'appointments', label: 'Appointments', icon: 'CalendarDays' },
      { id: 'records', label: 'My records', icon: 'FolderHeart' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox' },
      { id: 'profile', label: 'Profile', icon: 'UserRound' },
    ],
  },
  {
    id: 'receptionist',
    label: 'Receptionist',
    description: 'Keep the clinic day moving.',
    firstPage: 'desk',
    navigation: [
      { id: 'desk', label: 'Check-in desk', icon: 'PanelsTopLeft' },
      { id: 'registration', label: 'Register & book', icon: 'UserRoundPlus' },
      { id: 'appointments', label: 'Appointments', icon: 'CalendarDays' },
      { id: 'waiting', label: 'Waiting list', icon: 'ClipboardList' },
      { id: 'contact', label: 'Contact work', icon: 'MessagesSquare' },
      { id: 'collections', label: 'Collections', icon: 'WalletCards' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox' },
    ],
  },
  {
    id: 'doctor',
    label: 'Doctor',
    description: 'Plan your day and care.',
    firstPage: 'doctorSchedule',
    navigation: [
      { id: 'doctorSchedule', label: 'My schedule', icon: 'CalendarDays' },
      { id: 'consultations', label: 'Consultations', icon: 'Stethoscope' },
      { id: 'clinical', label: 'Notes & prescriptions', icon: 'FileHeart' },
      { id: 'followup', label: 'Follow-up', icon: 'ClipboardPlus' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox' },
    ],
  },
  {
    id: 'manager',
    label: 'Manager',
    description: 'Guide clinic operations.',
    firstPage: 'operations',
    navigation: [
      { id: 'operations', label: 'Overview', icon: 'ChartNoAxesCombined' },
      { id: 'desk', label: 'Appointment desk', icon: 'PanelsTopLeft' },
      { id: 'appointments', label: 'Appointments', icon: 'CalendarDays' },
      { id: 'waiting', label: 'Waiting list', icon: 'ClipboardList' },
      { id: 'managerSchedule', label: 'Schedule & leave', icon: 'CalendarClock' },
      { id: 'contact', label: 'Contact work', icon: 'MessagesSquare' },
      { id: 'finance', label: 'Financials', icon: 'ChartNoAxesCombined' },
      { id: 'reports', label: 'Reports & exports', icon: 'ChartPie' },
      { id: 'settings', label: 'Settings & staff', icon: 'Settings2' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox' },
    ],
  },
];

export function findRole(roleId) {
  return roles.find((role) => role.id === roleId) ?? roles[0];
}
