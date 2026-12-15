export const roles = [
  {
    id: 'patient',
    label: 'Patient',
    description: 'Find care and appointments.',
    firstPage: 'home',
    navigation: [
      { id: 'home', label: 'Overview', icon: 'House', group: 'Care' },
      { id: 'access', label: 'Access & identity', icon: 'KeyRound', group: 'Account' },
      { id: 'directory', label: 'Find a doctor', icon: 'Search', group: 'Care' },
      { id: 'appointments', label: 'Appointments', icon: 'CalendarDays', group: 'Care' },
      { id: 'records', label: 'My records', icon: 'FolderHeart', group: 'Care' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox', group: 'Account' },
      { id: 'profile', label: 'Profile', icon: 'UserRound', group: 'Account' },
    ],
  },
  {
    id: 'receptionist',
    label: 'Receptionist',
    description: 'Keep the clinic day moving.',
    firstPage: 'desk',
    navigation: [
      { id: 'desk', label: 'Check-in desk', icon: 'PanelsTopLeft', group: 'Care' },
      { id: 'registration', label: 'Register & book', icon: 'UserRoundPlus', group: 'Care' },
      { id: 'directory', label: 'Find a doctor', icon: 'Search', group: 'Care' },
      { id: 'appointments', label: 'Appointments', icon: 'CalendarDays', group: 'Care' },
      { id: 'waiting', label: 'Waiting list', icon: 'ClipboardList', group: 'Care' },
      { id: 'contact', label: 'Contact work', icon: 'MessagesSquare', group: 'Operations' },
      { id: 'collections', label: 'Collections', icon: 'WalletCards', group: 'Operations' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox', group: 'Operations' },
      { id: 'profile', label: 'Account', icon: 'UserRound', group: 'Account' },
    ],
  },
  {
    id: 'doctor',
    label: 'Doctor',
    description: 'Plan your day and care.',
    firstPage: 'doctorSchedule',
    navigation: [
      { id: 'doctorSchedule', label: 'My schedule', icon: 'CalendarDays' },
      { id: 'directory', label: 'Find a doctor', icon: 'Search' },
      { id: 'consultations', label: 'Consultations', icon: 'Stethoscope' },
      { id: 'clinical', label: 'Notes & prescriptions', icon: 'FileHeart' },
      { id: 'followup', label: 'Follow-up', icon: 'ClipboardPlus' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox' },
      { id: 'profile', label: 'Account', icon: 'UserRound', group: 'Account' },
    ],
  },
  {
    id: 'manager',
    label: 'Manager',
    description: 'Guide clinic operations.',
    firstPage: 'operations',
    navigation: [
      { id: 'operations', label: 'Overview', icon: 'ChartNoAxesCombined', group: 'Operations' },
      { id: 'desk', label: 'Appointment desk', icon: 'PanelsTopLeft', group: 'Care' },
      { id: 'appointments', label: 'Appointments', icon: 'CalendarDays', group: 'Care' },
      { id: 'directory', label: 'Find a doctor', icon: 'Search', group: 'Care' },
      { id: 'waiting', label: 'Waiting list', icon: 'ClipboardList', group: 'Care' },
      {
        id: 'managerSchedule',
        label: 'Schedule & leave',
        icon: 'CalendarClock',
        group: 'Operations',
      },
      { id: 'contact', label: 'Contact work', icon: 'MessagesSquare', group: 'Operations' },
      { id: 'finance', label: 'Financials', icon: 'ChartNoAxesCombined', group: 'Operations' },
      { id: 'reports', label: 'Reports & exports', icon: 'ChartPie', group: 'Admin' },
      { id: 'settings', label: 'Settings & staff', icon: 'Settings2', group: 'Admin' },
      { id: 'inbox', label: 'Inbox', icon: 'Inbox', group: 'Admin' },
      { id: 'profile', label: 'Account', icon: 'UserRound', group: 'Account' },
    ],
  },
];

export function findRole(roleId) {
  return roles.find((role) => role.id === roleId) ?? roles[0];
}
