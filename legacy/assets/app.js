const roles = {
  patient: { label: 'Patient', title: 'Patient home', nav: [['home', 'Overview'], ['access', 'Access & identity'], ['directory', 'Find a doctor'], ['appointments', 'Appointments'], ['records', 'My records'], ['inbox', 'Inbox'], ['profile', 'Profile']] },
  receptionist: { label: 'Receptionist', title: 'Reception desk', nav: [['desk', 'Check-in desk'], ['registration', 'Register & book'], ['appointments', 'Appointments'], ['waiting', 'Waiting list'], ['contact', 'Contact work'], ['collections', 'Collections'], ['inbox', 'Inbox']] },
  doctor: { label: 'Doctor', title: 'Doctor workspace', nav: [['doctorSchedule', 'My schedule'], ['consultations', 'Consultations'], ['clinical', 'Notes & prescriptions'], ['followup', 'Follow-up'], ['inbox', 'Inbox']] },
  manager: { label: 'Manager', title: 'Clinic operations', nav: [['operations', 'Overview'], ['desk', 'Appointment desk'], ['appointments', 'Appointments'], ['waiting', 'Waiting list'], ['managerSchedule', 'Schedule & leave'], ['contact', 'Contact work'], ['finance', 'Financials'], ['reports', 'Reports & exports'], ['settings', 'Settings & staff'], ['inbox', 'Inbox']] }
};

const demo = {
  doctors: [
    { name: 'Dr. Yasmine Karim', specialization: 'Cardiology', types: 'Consultation · Follow-up', fee: 500, followupFee: 300, slots: ['Sun 10:30', 'Mon 11:00', 'Tue 09:30'] },
    { name: 'Dr. Ahmed Ali', specialization: 'Dermatology', types: 'Consultation', fee: 400, slots: ['Sun 11:15', 'Tue 10:00', 'Wed 12:00'] },
    { name: 'Doctor profile placeholder', specialization: 'Specialization to be configured', types: 'Consultation', fee: null, slots: [] }
  ],
  appointments: [
    { ref: 'DEMO-24091', patient: 'Mariam Hassan', doctor: 'Dr. Yasmine Karim', type: 'Consultation', start: 'Sun 10:30', end: '11:00', status: 'Confirmed', fee: 500 },
    { ref: 'DEMO-24104', patient: 'Omar Ali', doctor: 'Dr. Ahmed Ali', type: 'Consultation', start: 'Sun 11:15', end: '11:45', status: 'Confirmed', fee: 400 },
    { ref: 'DEMO-24108', patient: 'Salma Youssef', doctor: 'Dr. Yasmine Karim', type: 'Follow-up', start: 'Sun 11:00', end: '11:15', status: 'Checked in', fee: 300 }
  ],
  inbox: [
    { title: 'Appointment confirmed', detail: 'DEMO-24091 · Inbox item is simulated; no message was sent.', state: 'Queued · simulated' },
    { title: 'External delivery failure example', detail: 'Failure is visible to responsible staff; the appointment remains unchanged.', state: 'Failed · simulated' },
    { title: 'Schedule review', detail: 'Review the affected appointment list before deciding.', state: 'Unread · simulated' }
  ],
  contacts: [{ patient: 'Mariam Hassan', original: 'DEMO-24091 · clinic cancellation example', status: 'Awaiting contact', attempts: 'No attempts recorded' }]
};

const state = {
  role: 'patient',
  page: 'landing',
  theme: localStorage.getItem('medicare-demo-theme') || (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'),
  collapsed: false,
  moreOpen: false,
  busy: false,
  noteFinal: false,
  visit: 'Checked in',
  impactFresh: false,
  collection: 300,
  refund: 100,
  charge: 500,
  doctorFilter: 'all',
  availabilityFilter: 'any'
};

const app = document.querySelector('#app');
const esc = value => String(value ?? '').replace(/[&<>"']/g, char => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[char]));
const badge = (text, tone = 'neutral') => `<span class="badge ${tone}">${esc(text)}</span>`;
const button = (label, action, kind = 'secondary', extra = '') => `<button class="btn ${kind}" type="button" data-action="${action}" ${extra}>${label}</button>`;
const panel = (title, body, actions = '') => `<section class="panel"><div class="panel-head"><h2>${title}</h2>${actions}</div>${body}</section>`;
const field = (label, input, hint = '') => `<label class="field"><span>${label}</span>${input}${hint ? `<small>${hint}</small>` : ''}</label>`;
const notice = (text, tone = 'info') => `<div class="notice ${tone}" role="note">${text}</div>`;
const actionBar = (...items) => `<div class="actions">${items.join('')}</div>`;
const icon = name => {
  const paths = { home:'<path d="m3 10 9-7 9 7v10a1 1 0 0 1-1 1h-6v-6h-4v6H4a1 1 0 0 1-1-1z"/>', access:'<circle cx="8" cy="8" r="4"/><path d="M14 8h7m-3 0v4m-3-4v3M3 21a7 7 0 0 1 10-6"/>', directory:'<circle cx="10" cy="8" r="4"/><path d="M3 21a7 7 0 0 1 14 0m3-12v6m-3-3h6"/>', appointments:'<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M16 3v4M8 3v4M3 10h18m-13 4h3m-3 4h7"/>', records:'<path d="M6 3h9l4 4v14H6a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2z"/><path d="M14 3v5h5M8 13h8m-8 4h8"/>', inbox:'<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M3 13h5l2 3h4l2-3h5"/>', profile:'<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>', desk:'<path d="M3 20h18M5 20V9l7-5 7 5v11M9 20v-6h6v6"/>', registration:'<circle cx="9" cy="8" r="4"/><path d="M2 21a7 7 0 0 1 14 0m4-13v8m-4-4h8"/>', waiting:'<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>', contact:'<path d="M4 5h16v12H9l-5 4z"/><path d="M8 9h8m-8 4h5"/>', collections:'<rect x="3" y="5" width="18" height="15" rx="2"/><path d="M3 10h18m-13 5h4"/>', doctorSchedule:'<rect x="3" y="4" width="18" height="17" rx="2"/><path d="M8 2v4m8-4v4M3 9h18m-12 4v4m-2-2h4"/>', consultations:'<path d="M4 4h16v13H9l-5 4z"/><path d="M8 10h8m-8 3h5"/>', clinical:'<path d="M6 3h12v18H6z"/><path d="M9 8h6m-6 4h6m-6 4h4"/>', followup:'<path d="M20 7v5h-5M4 17v-5h5"/><path d="M5.5 9a7 7 0 0 1 12-2L20 12m-16 0 2.5 5a7 7 0 0 0 12-2"/>', operations:'<path d="M3 3v18h18"/><path d="m7 14 4-4 3 3 6-7"/>', managerSchedule:'<rect x="3" y="4" width="18" height="17" rx="2"/><path d="M8 2v4m8-4v4M3 9h18m-12 5 2 2 4-4"/>', finance:'<path d="M4 19V5m0 14h17M8 15l4-4 3 3 5-7"/>', reports:'<path d="M4 20V4m0 16h17M8 16v-4m4 4V8m4 8v-6m4 6V5"/>', settings:'<circle cx="12" cy="12" r="3"/><path d="m19 13 2 1-2 4-2-1-2 1v2H9v-2l-2-1-2 1-2-4 2-1v-2l-2-1 2-4 2 1 2-1V4h6v2l2 1 2-1 2 4-2 1z"/>' };
  if (name === 'info') paths.info = '<circle cx="12" cy="12" r="9"/><path d="M12 11v5m0-8h.01"/>';
  return `<svg class="icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths[name] || paths.home}</svg>`;
};

function render() {
  document.body.dataset.theme = state.theme;
  if (state.page === 'landing') { app.innerHTML = landingPage(); bindCurrentView(); return; }
  const role = roles[state.role];
  const mainTabs = role.nav.slice(0, 4);
  const moreTabs = role.nav.slice(4);
  const navButton = ([id, label]) => `<button type="button" class="nav-item ${state.page === id ? 'current' : ''}" data-page="${id}" aria-label="${esc(label)}" title="${esc(label)}" ${state.page === id ? 'aria-current="page"' : ''}>${icon(id)}<span>${esc(label)}</span></button>`;
  app.innerHTML = `
    <div class="layout ${state.collapsed ? 'sidebar-collapsed' : ''}">
      <aside class="sidebar" aria-label="Primary navigation">
        <a class="brand" href="#" data-action="landing" aria-label="MediCare home"><span class="brand-symbol" aria-hidden="true">M</span><span><strong>MediCare</strong><small>Care, made clearer</small></span></a>
        <button type="button" class="collapse-nav" data-action="collapse-nav" aria-label="${state.collapsed ? 'Expand' : 'Collapse'} navigation">${icon('home')}<span>${state.collapsed ? 'Expand' : 'Collapse'} menu</span></button>
        <label class="role-label" for="roleSelect">Demo role</label>
        <select id="roleSelect" class="control" aria-label="Choose a demonstration role">${Object.entries(roles).map(([key, item]) => `<option value="${key}" ${key === state.role ? 'selected' : ''}>${item.label}</option>`).join('')}</select>
        <nav class="main-nav" aria-label="${role.label} navigation">${role.nav.length > 5 ? '<p class="nav-group-label">Workspace</p>' : ''}${role.nav.map(navButton).join('')}</nav>
        <div class="sidebar-foot">One clinic · prototype values only<br><span>Africa/Cairo · INITIAL SETTING</span></div>
      </aside>
      <main class="main-area">
        <header class="topbar"><div><p class="eyebrow">${role.label} workspace</p><h1>${pageTitle()}</h1></div><div class="top-actions"><button class="demo-pill" type="button" data-action="about">${icon('info')}<span>Demo</span></button>${button(state.theme === 'dark' ? 'Light theme' : 'Dark theme', 'theme', 'secondary', 'aria-pressed="' + (state.theme === 'dark') + '"')}${state.role === 'patient' ? button('Book a visit', 'open-booking', 'primary') : ''}</div></header>
        <div id="liveMessage" class="sr-only" aria-live="polite" aria-atomic="true"></div>
        ${renderPage()}
        <footer class="app-footer">For demonstration only. No real appointments, records, messages or payments.</footer>
      </main>
      <nav class="mobile-tabs" aria-label="${role.label} quick navigation">${mainTabs.map(navButton).join('')}${moreTabs.length ? `<button type="button" class="nav-item more-toggle" data-action="more-menu" aria-expanded="${state.moreOpen}">${icon('settings')}<span>More</span></button>` : ''}</nav>
      ${state.moreOpen && moreTabs.length ? `<div class="more-backdrop" data-action="more-close"><section class="more-sheet" role="dialog" aria-modal="true" aria-label="More navigation"><div class="more-sheet-head"><h2>More</h2><button class="icon-close" type="button" data-action="more-close" aria-label="Close navigation">×</button></div>${moreTabs.map(navButton).join('')}</section></div>` : ''}
    </div>
    <dialog id="actionDialog" class="dialog" aria-labelledby="dialogTitle" aria-describedby="dialogDescription"><div id="dialogContent"></div></dialog>
  `;
  bindCurrentView();
}

function landingPage() {
  const rolesIntro = { patient:'Explore care and your personal information.', receptionist:'Keep the clinic day moving smoothly.', doctor:'Manage your schedule and clinical work.', manager:'See the operation and make informed decisions.' };
  return `<main class="landing">
    <header class="landing-header"><a class="brand" href="#" data-action="landing" aria-label="MediCare home"><span class="brand-symbol" aria-hidden="true">M</span><span><strong>MediCare</strong><small>Care, made clearer</small></span></a><div class="landing-tools"><button class="demo-pill" type="button" data-action="about">${icon('info')}<span>Demo</span></button>${button(state.theme === 'dark' ? 'Light theme' : 'Dark theme','theme','secondary','aria-pressed="'+(state.theme === 'dark')+'"')}</div></header>
    <section class="hero"><div class="hero-blobs" aria-hidden="true"><i></i><i></i><i></i></div><div class="hero-copy"><span class="eyebrow">A brighter kind of care</span><h1>Better care starts with a clearer next step.</h1><p>Find the right care, understand what comes next, and feel at home along the way.</p><div class="hero-actions">${button('Book a visit','landing-book','primary')}${button('I work at the clinic','landing-roles','secondary')}</div><svg class="ecg-art" viewBox="0 0 600 80" aria-hidden="true"><path class="ecg-path" d="M0 42h140l18 0 14-24 19 49 24-64 25 39h56l18 0 13-16 18 31 22-48 21 33h212"/></svg></div>
      <div class="preview-wrap"><article class="booking-preview"><div class="preview-top"><span class="preview-icon">${icon('appointments')}</span><div><span class="eyebrow">Quick preview</span><h2>Pick a time to visit</h2></div></div><p>Choose an example day and time to see how booking works.</p><label class="field"><span>Day</span><select id="previewDay" class="control"><option>Sunday</option><option>Monday</option><option>Tuesday</option><option>Wednesday</option></select></label><div class="preview-times" role="group" aria-label="Choose an example time">${['10:30','11:00','12:00'].map((time,i)=>`<button class="slot ${i===0?'selected':''}" type="button" data-preview-time="${time}" aria-pressed="${i===0}">${time}</button>`).join('')}</div><button class="btn primary preview-confirm" type="button" data-action="preview-confirm">Confirm example</button><p class="preview-disclosure">This is a demo only. A displayed time is not reserved.</p><p class="preview-result" id="previewResult" role="status" aria-live="polite"></p></article></div>
    </section>
    <section class="role-section" id="roleTiles"><div class="section-intro"><span class="eyebrow">Choose your way in</span><h2>What brings you here?</h2><p>Pick a workspace to explore the prototype.</p></div><div class="role-grid">${Object.entries(roles).map(([key,item],i)=>`<button class="role-tile glow-${i+1}" type="button" data-role-entry="${key}"><span class="role-icon">${icon(['profile','desk','consultations','operations'][i])}</span><span class="role-tile-copy"><strong>${item.label}</strong><small>${rolesIntro[key]}</small></span><span class="role-arrow" aria-hidden="true">→</span></button>`).join('')}</div></section>
    <footer class="landing-footer">MediCare · A local prototype with synthetic examples</footer>
    <div id="liveMessage" class="sr-only" aria-live="polite" aria-atomic="true"></div><dialog id="actionDialog" class="dialog" aria-labelledby="dialogTitle" aria-describedby="dialogDescription"><div id="dialogContent"></div></dialog>
  </main>`;
}

function pageTitle() {
  const labels = Object.fromEntries(roles[state.role].nav);
  return labels[state.page] || roles[state.role].title;
}

function renderPage() {
  const views = {
    home: patientHome, access: accessPage, directory: directoryPage, appointments: appointmentsPage, records: recordsPage, inbox: inboxPage, profile: profilePage,
    desk: deskPage, registration: registrationPage, waiting: waitingPage, contact: contactPage, collections: collectionsPage,
    doctorSchedule: doctorSchedulePage, consultations: consultationPage, clinical: clinicalPage, followup: followupPage,
    operations: operationsPage, managerSchedule: managerSchedulePage, finance: financePage, reports: reportsPage, settings: settingsPage
  };
  return (views[state.page] || patientHome)();
}

function patientHome() {
  return `<div class="grid three">${metric('Upcoming appointments', '2', 'Current-state demo list')}${metric('Follow-up options', '1', 'Recommendation-bound')}${metric('Inbox', String(demo.inbox.length), 'Persistent inbox concept')}</div>
    ${notice('INITIAL SETTING values and synthetic examples are for interface review only. Actual hours, schedules, durations, fees and cutoffs remain OPEN (D-06).')}
    ${panel('Find a doctor', `<p>Browse published availability at the single clinic location. No patient names, booked details, or private leave reasons appear in directory results.</p>${actionBar(button('Browse doctors', 'go-directory', 'primary'))}`)}
    ${panel('Next appointment', appointmentCard(demo.appointments[0], true), actionBar(button('View appointments', 'go-appointments')))}
    ${panel('Records and follow-up', `<p>Only your finalized/released information appears here. Draft clinical content is not visible to patients.</p>${actionBar(button('View my records', 'go-records'), button('Review inbox', 'go-inbox'))}`)}`;
}
function metric(label, value, noteText) { return `<article class="metric"><span>${label}</span><strong>${value}</strong><small>${noteText}</small></article>`; }
function directoryPage() {
  const list = demo.doctors.filter(doc => (state.doctorFilter === 'all' || doc.specialization === state.doctorFilter) && (state.availabilityFilter !== 'today' || doc.slots.length));
  return `${notice('Availability shown here is a synthetic illustration of published eligible slots. A displayed slot is not a reservation; confirmation must recheck it.', 'warning')}
    ${panel('Search published doctors', `<div class="filters">${field('Specialization', `<select class="control" id="specializationFilter"><option value="all">All specializations</option><option ${state.doctorFilter === 'Cardiology' ? 'selected' : ''}>Cardiology</option><option ${state.doctorFilter === 'Dermatology' ? 'selected' : ''}>Dermatology</option></select>`)}${field('Availability', `<select class="control" id="availabilityFilter"><option value="any">Any published slot</option><option value="today" ${state.availabilityFilter === 'today' ? 'selected' : ''}>Show with slots</option><option value="none">No matching slots (demo)</option></select>`)}${button('Apply filters', 'filter-doctors', 'primary')}</div><p class="muted">Clinic address: [single clinic address — placeholder, not a real address]</p>`)}
    <div class="doctor-list">${(state.availabilityFilter === 'none' ? [] : list).map((doc, index) => doctorCard(doc, index)).join('') || `<div class="empty">No matching published slots. Try another filter; availability is not inferred beyond published schedules.</div>`}</div>`;
}
function doctorCard(doc, index) {
  return `<article class="doctor-card"><div class="avatar" role="img" aria-label="Default doctor profile image placeholder">${index === 2 ? '＋' : 'D'}</div><div class="doctor-copy"><div class="card-title"><h2>${esc(doc.name)}</h2>${badge('Synthetic profile', 'info')}</div><p>${esc(doc.specialization)} · ${esc(doc.types)}</p><p class="muted">Profile image/description fields require schema confirmation. Single clinic; no geographic discovery.</p><div class="slot-list" aria-label="Illustrative time choices">${doc.slots.map(slot => `<button class="slot" type="button" data-slot="${esc(slot)}" data-doctor="${esc(doc.name)}">${esc(slot)}</button>`).join('') || '<span class="muted">No published slots shown</span>'}</div></div><div class="doctor-price">${doc.fee == null ? 'Fee not configured' : `EGP ${doc.fee} <small>INITIAL SETTING example</small>`}${button('Choose', `book-doctor:${index}`, 'primary')}</div></article>`;
}
function appointmentCard(item, patientView = false) {
  const canAssist = state.role === 'receptionist' || state.role === 'manager';
  const actions = patientView ? actionBar(button('Cancel', `cancel:${item.ref}`), button('Reschedule', `reschedule:${item.ref}`)) : canAssist ? actionBar(button('Check in', `checkin:${item.ref}`, 'primary'), button('Cancel', `cancel:${item.ref}`), button('Reschedule', `reschedule:${item.ref}`)) : '';
  return `<article class="appointment-card"><div class="card-title"><strong>${esc(item.start)}–${esc(item.end)}</strong>${badge(item.status, statusTone(item.status))}</div><p>${patientView ? esc(item.doctor) : `${esc(item.patient)} · ${esc(item.doctor)}`}</p><p>${esc(item.type)} · ${esc(item.ref)} · Scheduled fee EGP ${item.fee} (not evidence of payment)</p>${actions}</article>`;
}
function statusTone(status) { return /confirmed|completed|finalized|collected|approved/i.test(status) ? 'success' : /cancel|failed|no-show|void/i.test(status) ? 'danger' : /pending|checked|queued|draft|waiting/i.test(status) ? 'warning' : 'neutral'; }
function appointmentsPage() {
  const own = state.role === 'patient';
  return `${notice('Appointment state is separate from visit state and clinical-record state. Scheduled times and saved fee terms remain distinct from actual attendance and collections.')}${panel('Current appointment list', `<div class="appointment-list">${demo.appointments.map(item => appointmentCard(item, own)).join('')}</div>${own ? actionBar(button('Book another appointment', 'open-booking', 'primary')) : ''}`)}${panel('History and state', '<p>Reschedules retain the previous and current time/version in history. Cancellations distinguish patient-requested from clinic-initiated. No cancellation or no-show fee is represented.</p>')}`;
}
function recordsPage() { return `${notice('Patient view contains only own finalized records, released prescriptions, released documents and labeled self-reported information. Drafts are not rendered.', 'info')}${panel('Released items', `<article class="record-card"><h3>Finalized encounter summary · synthetic</h3><p>Released by the original author. Full clinical content is intentionally omitted from this UI demo.</p>${badge('Finalized · released', 'success')}</article><article class="record-card"><h3>Prescription history</h3><p>Print view lists issue date, instructions, version and status when real authorized records exist.</p>${button('Open print preview', 'prescription-print')}</article><article class="record-card"><h3>Clinical documents</h3><p>Patient download requires authorization to be rechecked for each request. No file is stored in this prototype.</p>${badge('No real files', 'neutral')}</article>`)}`; }
function accessPage() { return `${notice('Access flows are illustrative only. Patient registration grants no staff privileges. Recovery must not reveal account existence; no account or message is created.')}${panel('Patient account access', `<div class="tabs"><button type="button" class="btn" data-access-tab="register">Create patient account</button><button type="button" class="btn" data-access-tab="signin">Sign in</button><button type="button" class="btn" data-access-tab="recover">Recover access</button></div><form id="accessForm" class="form-grid">${field('Full name (registration)', '<input class="control" name="accessName" autocomplete="name" required>')}${field('Email', '<input class="control" type="email" name="accessEmail" autocomplete="email" required>')}${field('Password', '<input class="control" type="password" name="accessPassword" autocomplete="new-password" required>')}<div class="form-actions">${button('Continue (demo only)', 'access-submit', 'primary')}</div></form><p id="accessHelp" class="muted">A patient account does not receive staff privileges. Password recovery uses a time-limited, single-use token in the intended system; this prototype sends nothing.</p>`)}`; }
function profilePage() { return `${notice('Synthetic profile only. Email/phone must be verified before an opted-in external channel can be used; no message provider is connected.')}${panel('Patient profile', `<form id="profileForm" class="form-grid">${field('Full name', '<input class="control" name="name" value="Mariam Hassan" required>')}${field('Date of birth', '<input class="control" type="date" name="dob" value="1991-02-15">')}${field('Email', '<input class="control" type="email" value="mariam@example.invalid" aria-describedby="emailState">', '<span id="emailState">Unverified demo value</span>')}${field('Phone', '<input class="control" type="tel" value="[placeholder]" aria-describedby="phoneState">', '<span id="phoneState">Unverified demo value</span>')}${field('Notification preference', '<select class="control"><option>Neither until verified</option><option>Email (verified only)</option><option>SMS (verified only)</option><option>Both (verified only)</option></select>')}<div class="form-actions">${button('Simulate profile update', 'profile-save', 'primary')}</div></form>`)}`; }
function inboxPage() { return `${notice('Inbox examples persist only for this browser session. Channel states are examples; provider acceptance is not delivery, delivery is not read, and no external message is sent.')}${panel('Inbox', `<div class="inbox-list">${demo.inbox.map((item, index) => `<article class="inbox-item"><div><h3>${esc(item.title)}</h3><p>${esc(item.detail)}</p></div><div>${badge(item.state, index === 1 ? 'danger' : 'info')}${button('Mark read', `read:${index}`)}</div></article>`).join('')}</div><p>Reminder example: 24 hours before the current start, only while that time is in the future. Reschedule/cancellation invalidates obsolete reminder work.</p>`)}`; }

function deskPage() { return `${notice('Operational-only view: no symptoms, diagnoses, prescriptions, note contents, attachment contents or private leave reasons are shown.')}${panel('Today · clinic operational agenda', `<div class="appointment-list">${demo.appointments.map(item => appointmentCard(item)).join('')}</div>${actionBar(button('Open waiting list', 'go-waiting'), button('Register patient', 'go-registration', 'primary'))}`)}`; }
function registrationPage() { return `${notice('Search possible identity/contact matches before creating a patient. Potential duplicates are reviewed; records are never auto-merged. Linking a portal account requires verified contact and a Manager identity-verification decision.', 'warning')}${panel('Assisted registration', `<form id="registrationForm" class="form-grid">${field('Search existing identity/contact', '<input class="control" name="search" placeholder="Search synthetic records" required>')}${field('Full name', '<input class="control" name="fullName" required>')}${field('Date of birth', '<input class="control" type="date" name="dateOfBirth">')}${field('Phone', '<input class="control" type="tel" name="phone">')}${field('Email', '<input class="control" type="email" name="email">')}<div class="form-actions">${button('Review possible duplicates', 'duplicate-review')}${button('Continue after verification', 'assisted-register', 'primary')}</div></form><div id="identityStep" class="subpanel"><h3>Identity-link review step</h3><p>Manager decision record required; acceptable evidence is unresolved (OPEN D-05). Do not infer the evidence method from this screen.</p></div>`)}`; }
function waitingPage() { return `${notice('Waiting list includes checked-in, not-yet-seen people ordered by scheduled appointment time, not arrival time. Late arrival is a coordination flag, not an automatic denial.')}${panel('Checked-in queue', `<div class="queue-list">${demo.appointments.filter(x => x.status === 'Checked in').concat(demo.appointments.slice(0, 2)).map((item, i) => `<article class="queue-item"><div><strong>${esc(item.patient)}</strong><p>Scheduled: ${esc(item.start)} · Actual arrival: ${i === 0 ? '10:10 (early)' : '10:42 (late)'}</p></div><div>${badge(i === 1 ? 'Late arrival' : 'Checked in', i === 1 ? 'warning' : 'info')}${button('Record attendance', `attendance:${i}`)}</div></article>`).join('')}</div><p class="muted">Queue exceptions require a recorded reason. No automatic priority scoring.</p>`)}`; }
function contactPage() { return `${notice('A sent message is not a resolved contact task or patient agreement. An unreachable patient remains open and is never marked no-show because of non-response.')}${panel('Clinic cancellation contact work', `<div class="appointment-list">${demo.contacts.map((item, i) => `<article class="appointment-card"><div class="card-title"><strong>${esc(item.patient)}</strong>${badge(item.status, 'warning')}</div><p>${esc(item.original)}</p><p>${esc(item.attempts)}</p><p>Record patient agreement before a replacement. Different doctor requires explicit agreement; a follow-up recommendation does not transfer.</p>${actionBar(button('Record attempt', `contact-attempt:${i}`), button('Record agreement', `contact-agreement:${i}`, 'primary'))}</article>`).join('')}</div>`)}`; }
function collectionsPage() { return financeCommon(false); }
function doctorSchedulePage() { return `${notice('Accessible agenda list is provided instead of a drag-only calendar. Pending schedule/leave proposals do not open or block slots; manager publication/approval is separate.')}${panel('My agenda · synthetic', `<div class="agenda-list"><div><strong>09:00–09:30</strong><span>Published working interval · Consultation slot</span></div><div><strong>10:30–11:00</strong><span>Scheduled appointment · actual arrival not recorded</span></div><div><strong>13:00–14:00</strong><span>Break · INITIAL SETTING</span></div></div>${actionBar(button('Propose working time', 'proposal'), button('Request leave', 'leave-request', 'primary'))}<div class="subpanel"><h3>Pending proposal</h3><p>Awaiting Manager review; it does not change public availability.</p></div>`)}`; }
function consultationPage() { return `${notice('Assigned consultations only. Actual start/end are separate from scheduled times. Finishing a visit does not finalize documentation.')}${panel('Assigned visit', `<div class="grid two">${metric('Visit lifecycle', state.visit, 'Not arrived → checked in → in consultation → finished')}${metric('Appointment lifecycle', 'Confirmed', 'Separate state; saved appointment history')}</div><p><strong>Scheduled:</strong> 10:30–11:00 · <strong>Actual arrival:</strong> 10:24 · <strong>Actual consultation:</strong> ${state.visit === 'In consultation' ? 'Started · end not recorded' : 'Not started'}</p>${actionBar(button(state.visit === 'Checked in' ? 'Start consultation' : 'Finish consultation', state.visit === 'Checked in' ? 'visit-start' : 'visit-finish', 'primary'))}`)}`; }
function clinicalPage() { const noteSections = [['symptoms', 'Symptoms'], ['diagnosis', 'Diagnosis'], ['treatment', 'Treatment notes']].map(([key, title]) => `<div class="note-section">${field(title, `<textarea class="control" name="${key}" rows="3"></textarea>`)}<label class="checkline"><input class="not-assessed" type="checkbox" data-section="${key}"> Not assessed</label>${field(`Reason if ${title.toLowerCase()} not assessed`, `<input id="reason-${key}" class="control" disabled>` )}</div>`).join(''); return `${notice('Only the original author can read/edit drafts and finalize/amend their content. Patient sees finalized/released items only; Receptionist and Manager have no clinical-content access.')}${panel('Encounter note · author draft', `<form id="noteForm">${noteSections}<p>Status: ${badge(state.noteFinal ? 'Finalized · original preserved' : 'Draft · author only', state.noteFinal ? 'success' : 'warning')}</p><div class="actions">${button('Save draft (simulation)', 'note-draft')}${button('Finalize note', 'note-finalize', 'primary')}${button('Append amendment', 'note-amend')}</div></form>`) + panel('Prescription editor', `<p>Draft is author-only; finalization releases to patient. Superseding/voiding preserves original with reason and version link. No suggestions are generated.</p>${actionBar(button('Create draft', 'prescription-draft'), button('Finalize prescription', 'prescription-finalize', 'primary'), button('Print view', 'prescription-print'))}`) + panel('Clinical documents', `<p>Allowed file types: PDF, JPEG, PNG. Maximum 10 MB. Validation/storage/release are shown as design states only; no file is uploaded or stored.</p>${field('Choose local test file', '<input class="control" id="documentFile" type="file" accept="application/pdf,image/jpeg,image/png">')}<div class="actions">${button('Validate selected file', 'document-validate')}${button('Release document', 'document-release', 'primary')}</div>`)}`; }
function followupPage() { return `${notice('Follow-up eligibility comes from the author of a completed consultation and is bound to the same patient and doctor. A patient cannot create eligibility by choosing Follow-up.')}${panel('Recommendation lifecycle', `<div class="grid two">${metric('Recommendation', 'DEMO-FU-5043', 'Synthetic author-created example')}${metric('Available active booking', '1 maximum', 'One per recommendation')}</div><p>Completion consumes the recommendation. Cancellation, no-show, or arrived-but-not-seen releases an unused recommendation for one new same-doctor booking.</p>${actionBar(button('Create recommendation (after completed visit)', 'recommendation', 'primary'), button('Book eligible follow-up', 'followup-booking'))}<p class="muted">15-minute follow-up may fit a free 09:30–09:45 interval; a 30-minute consultation does not.</p>`)}`; }
function operationsPage() { return `${notice('Manager operational access does not grant clinical-record access or authority to edit actual consultation timestamps.')}${panel('Operations overview', `<div class="grid three">${metric('Schedule proposals', '2', 'Synthetic review queue')}${metric('Contact work', String(demo.contacts.length), 'Unresolved until patient agreement')}${metric('Current-state report', 'Available', 'Synthetic local preview only')}</div>${actionBar(button('Review schedule impact', 'go-managerSchedule', 'primary'), button('Open reports', 'go-reports'))}`)}`; }
function managerSchedulePage() { return `${notice('Approval must use a current affected set. Pending leave does not block bookings. In-progress visits require direct coordination and are never auto-ended.')}${panel('Schedule / leave impact review', `<div class="impact-list"><div><strong>Proposed absence</strong><span>Thu 13:00–15:00 · private reason not displayed to patients/reception</span></div><div><strong>Current affected unstarted appointments</strong><span id="affectedCount">2 synthetic bookings</span></div></div><div class="actions">${button('Simulate changed affected set', 'impact-stale')}${button('Refresh impact review', 'impact-refresh')}${button('Approve with listed cancellations', 'impact-approve', 'primary')}${button('Reject proposal', 'impact-reject', 'danger')}</div><p id="impactState" class="notice warning">Review must be refreshed before approval if affected appointments changed.</p>`) + panel('Manager decisions', '<p>Records decision, actor and proposal version. Withdrawing approved leave may restore eligible availability, but cancelled appointments are not revived.</p>')}`; }
function financePage() { return financeCommon(true); }
function financeCommon(manager) {
  const net = Math.max(0, state.collection - state.refund); const balance = Math.max(0, state.charge - net);
  return `${notice('Manual collection only. No payment form or gateway. Scheduled fee is not proof of payment; collections are recorded outside the app.', 'warning')}${panel('Synthetic completed-visit ledger', `<div class="grid four">${metric('Completed-visit charge', `EGP ${state.charge}`, 'Charge')}${metric('Recorded collections', `EGP ${state.collection}`, 'Manual collection')}${metric('Refunds / reversals', `EGP ${state.refund}`, 'Original entry retained')}${metric('Net / outstanding', `EGP ${net} / ${balance}`, 'Net collections / balance')}</div><p>Worked example: charge 500 EGP, collection 300, refund 100 → net collections 200, outstanding balance 300.</p><p>Collection, refund and charge correction attempts below are local simulations; no transaction is recorded.</p>${actionBar(button('Record collection', 'collection-dialog', 'primary'), manager ? button('Refund / adjust (reason required)', 'refund-dialog', 'danger') : '')}`)}`;
}
function reportsPage() { return `${notice('Reports are current-state synthetic examples. Export actions create no file and use no external service. No clinical notes are included.')}${panel('Report filters', `<div class="filters">${field('Period', '<select class="control" id="reportPeriod"><option>Current month</option><option>Previous month</option></select>')}${field('Dimension', '<select class="control" id="reportDimension"><option>All doctors</option><option>Cardiology</option><option>Dermatology</option></select>')}${button('Apply report filters', 'report-filter', 'primary')}</div>`)}${panel('Current-state report preview', `<div class="table-scroll" role="region" aria-label="Scrollable synthetic report table" tabindex="0"><table><thead><tr><th>Measure</th><th>Numerator</th><th>Denominator</th><th>Rate</th></tr></thead><tbody><tr><td>Patient-requested cancellation</td><td>7</td><td>198</td><td>3.5%</td></tr><tr><td>Clinic cancellation</td><td>4</td><td>198</td><td>2.0%</td></tr><tr><td>No-show</td><td>0</td><td>0</td><td>N/A (zero denominator)</td></tr></tbody></table></div><p>Rescheduled appointments count once at current scheduled time. No-show denominator: completed + no-show + arrived-but-not-seen. Timing displays sample sizes and excluded records when available; these synthetic values imply no performance claim.</p><div class="chart-summary" role="img" aria-label="Synthetic completed visits: 18; no-show: 2; clinic cancellations: 1"><span>Completed · 18</span><span>No-show · 2</span><span>Clinic cancelled · 1</span></div>${actionBar(button('Simulate PDF export', 'export:PDF', 'primary'), button('Simulate Excel export', 'export:Excel'))}`)}`; }
function settingsPage() { return `${notice('All values below are INITIAL SETTING examples and must be confirmed. Existing appointments keep historical terms; these controls do not update a backend.')}${panel('Current configurable settings', `<form id="settingsForm" class="form-grid">${field('Clinic time zone', '<input class="control" value="Africa/Cairo" required>')}${field('Working hours', '<input class="control" value="Sun–Thu · 09:00–17:00" required>')}${field('Break', '<input class="control" value="13:00–14:00">')}${field('Minimum notice', '<input class="control" type="number" min="0" value="2" required>')}${field('Maximum horizon (days)', '<input class="control" type="number" min="1" value="30" required>')}${field('Currency', '<select class="control"><option>EGP (example)</option><option>Unsupported currency</option></select>')}<div class="form-actions">${button('Validate settings (simulation)', 'settings-save', 'primary')}</div></form><div class="subpanel"><h3>Historical terms</h3><p>Changing a 24h cutoff to 48h does not rewrite existing booking terms. A 30-minute duration changed to 40 minutes leaves an existing 09:00–09:30 appointment unchanged. Time-zone changes are blocked while future active appointments exist.</p></div>`) + panel('Staff and doctor administration', `<div class="appointment-list"><article class="record-card"><h3>Doctor application · pending</h3><p>Unprivileged until Manager approval. Rejection publishes nothing.</p>${button('Review application', 'staff-review')}</article><article class="record-card"><h3>Reception account provisioning</h3><p>Only Manager provisions reception accounts and assigns one supported operational role. Deactivation retains authored history.</p>${button('Provision account (demo)', 'staff-review')}</article><article class="record-card"><h3>Specializations / doctor profile</h3><p>Display-name, image and profile fields need data-schema confirmation.</p>${button('Review profile fields', 'staff-review')}</article></div>`)}`; }

function bindCurrentView() {
  app.querySelector('#roleSelect')?.addEventListener('change', event => { state.role = event.target.value; state.page = roles[state.role].nav[0][0]; render(); });
  app.querySelectorAll('[data-page]').forEach(item => item.addEventListener('click', () => { state.page = item.dataset.page; state.moreOpen = false; render(); }));
  app.querySelectorAll('[data-role-entry]').forEach(item => item.addEventListener('click', () => { state.role = item.dataset.roleEntry; state.page = roles[state.role].nav[0][0]; render(); }));
  app.querySelectorAll('[data-preview-time]').forEach(item => item.addEventListener('click', () => { app.querySelectorAll('[data-preview-time]').forEach(slot => { slot.classList.remove('selected'); slot.setAttribute('aria-pressed','false'); }); item.classList.add('selected'); item.setAttribute('aria-pressed','true'); }));
  app.querySelectorAll('[data-access-tab]').forEach(tab => tab.addEventListener('click', () => setAccessMode(tab.dataset.accessTab)));
  app.querySelectorAll('[data-slot]').forEach(slot => slot.addEventListener('click', () => openDialog('booking', { doctor: slot.dataset.doctor, slot: slot.dataset.slot })));
  app.querySelectorAll('[data-action]').forEach(control => control.addEventListener('click', () => handleAction(control.dataset.action)));
  app.querySelectorAll('.not-assessed').forEach(toggle => toggle.addEventListener('change', event => {
    const reason = app.querySelector(`#reason-${event.target.dataset.section}`);
    reason.disabled = !event.target.checked;
    reason.required = event.target.checked;
    const section = app.querySelector(`[name="${event.target.dataset.section}"]`);
    section.required = !event.target.checked;
  }));
  const dialog = app.querySelector('#actionDialog');
  dialog?.addEventListener('click', event => { if (event.target === dialog) dialog.close(); });
  dialog?.addEventListener('close', () => { const prior = dialog.dataset.opener; if (prior) app.querySelector(`[data-focus-key="${prior}"]`)?.focus(); });
}

function setAccessMode(mode) {
  const form = app.querySelector('#accessForm');
  const name = form.elements.accessName;
  const password = form.elements.accessPassword;
  const help = app.querySelector('#accessHelp');
  const register = mode === 'register';
  name.disabled = !register;
  name.required = register;
  password.disabled = mode === 'recover';
  password.required = mode !== 'recover';
  password.autocomplete = register ? 'new-password' : 'current-password';
  help.textContent = mode === 'recover' ? 'If an account is eligible, recovery instructions would be sent with a time-limited, single-use token. The response never reveals whether an account exists; no message is sent in this prototype.' : register ? 'Patient registration does not grant staff privileges. This prototype does not create an account.' : 'Sign-in is represented for design review only; authentication is not implemented.';
}

function handleAction(action) {
  if (action === 'theme') { state.theme = state.theme === 'dark' ? 'light' : 'dark'; localStorage.setItem('medicare-demo-theme', state.theme); return render(); }
  if (action === 'landing') { state.page = 'landing'; state.moreOpen = false; return render(); }
  if (action === 'about') return openDialog('about');
  if (action === 'landing-book') { state.role = 'patient'; state.page = 'directory'; return render(); }
  if (action === 'landing-roles') { app.querySelector('#roleTiles')?.scrollIntoView({ behavior: 'smooth', block: 'start' }); return; }
  if (action === 'preview-confirm') { const result = app.querySelector('#previewResult'); const time = app.querySelector('[data-preview-time].selected')?.dataset.previewTime || '10:30'; const day = app.querySelector('#previewDay')?.value || 'Sunday'; result.textContent = `Example selected: ${day} at ${time}. This is simulated only; no appointment was booked or reserved.`; return; }
  if (action === 'collapse-nav') { state.collapsed = !state.collapsed; return render(); }
  if (action === 'more-menu') { state.moreOpen = true; return render(); }
  if (action === 'more-close') { state.moreOpen = false; return render(); }
  if (action.startsWith('go-')) { state.page = action.slice(3); return render(); }
  if (action === 'home') { state.page = roles[state.role].nav[0][0]; return render(); }
  if (action === 'open-booking') return openDialog('booking', { followup: false });
  if (action.startsWith('book-doctor:')) { const doc = demo.doctors[Number(action.split(':')[1])]; if (doc.fee == null) return toast('This synthetic profile has no configured fee; no booking can be offered.'); return openDialog('booking', { doctor: doc.name, slot: doc.slots[0] || '', followup: false }); }
  if (action.startsWith('cancel:')) return openDialog('cancel', { ref: action.split(':')[1] });
  if (action.startsWith('reschedule:')) return openDialog('reschedule', { ref: action.split(':')[1] });
  if (action.startsWith('checkin:')) return openDialog('checkin', { ref: action.split(':')[1] });
  if (action === 'filter-doctors') { state.doctorFilter = app.querySelector('#specializationFilter').value; state.availabilityFilter = app.querySelector('#availabilityFilter').value; return render(); }
  if (action === 'duplicate-review') return toast('Potential duplicate review opened (simulation); no records were merged.');
  if (action === 'assisted-register') return toast('Verification and duplicate review are required first. Demo did not create an account or patient record.');
  if (action === 'profile-save') return submitForm('profileForm', 'Profile update is simulated; no identity/contact data was saved.');
  if (action === 'access-submit') { const form = app.querySelector('#accessForm'); if (!form.reportValidity()) return; return toast('Access operation is only illustrated; no account was created, authenticated, or recovered.'); }
  if (action === 'read') { const index = Number(action.split(':')[1]); demo.inbox[index].state = 'Read · simulated'; return render(); }
  if (action.startsWith('attendance:')) return openDialog('attendance', { index: action.split(':')[1] });
  if (action.startsWith('contact-attempt:')) return toast('Contact attempt displayed in local demo only. Message not sent; contact work remains unresolved.');
  if (action.startsWith('contact-agreement:')) return openDialog('contactAgreement', { index: action.split(':')[1] });
  if (action === 'proposal' || action === 'leave-request') return openDialog(action);
  if (action === 'visit-start') { if (state.visit !== 'Checked in') return toast('A consultation may start only from Checked in state.'); state.visit = 'In consultation'; return render(); }
  if (action === 'visit-finish') { if (state.visit !== 'In consultation') return toast('No consultation is in progress.'); state.visit = 'Finished'; return render(); }
  if (action === 'note-draft') return submitForm('noteForm', 'Draft edit represented locally only; no clinical record was stored.');
  if (action === 'note-finalize') { if (state.noteFinal) return toast('This note is already finalized; add an attributed amendment instead.'); if (!validateNoteForm()) return; state.noteFinal = true; toast('Demo state: note finalized and original preserved. No clinical record was saved or released.'); return render(); }
  if (action === 'note-amend') return openDialog('amendment');
  if (action.startsWith('prescription-')) return action === 'prescription-print' ? printPrescription() : toast(action === 'prescription-draft' ? 'Prescription draft represented locally; no record created.' : 'Prescription finalization is simulated; no record released.');
  if (action === 'document-validate') return validateDocument();
  if (action === 'document-release') return toast('No document can be released because this prototype stores no files.');
  if (action === 'recommendation') return toast('A recommendation is permitted only after an author’s completed consultation. Local demo only.');
  if (action === 'followup-booking') return openDialog('booking', { doctor: 'Dr. Yasmine Karim', slot: 'Sun 10:30', followup: true });
  if (action === 'impact-stale') { state.impactFresh = false; app.querySelector('#affectedCount').textContent = '3 synthetic bookings (changed)'; app.querySelector('#impactState').textContent = 'Affected set changed: refresh the impact review before saving any decision.'; return; }
  if (action === 'impact-refresh') { state.impactFresh = true; app.querySelector('#impactState').textContent = 'Impact list refreshed. Current list: 3 synthetic unstarted appointments. This does not block bookings in a backend.'; return; }
  if (action === 'impact-approve') { if (!state.impactFresh) return toast('Refresh the stale impact review before approving. No cancellations were made.'); return toast('Decision is a local simulation; no leave was approved and no appointments were cancelled.'); }
  if (action === 'impact-reject') return toast('Decision is a local simulation; no leave request changed.');
  if (action === 'collection-dialog') return openDialog('collection');
  if (action === 'refund-dialog') return openDialog('refund');
  if (action.startsWith('export:')) return toast(`${action.split(':')[1]} export simulated with local values; no file was generated.`);
  if (action === 'report-filter') return toast('Report filters applied to the synthetic preview. Zero denominator remains N/A.');
  if (action === 'settings-save') return validateSettings();
  if (action === 'staff-review') return toast('Administrative review step shown; no account or profile change occurred.');
}

function toast(message) { const live = app.querySelector('#liveMessage'); if (live) live.textContent = message; let toastBox = app.querySelector('.toast'); if (!toastBox) { toastBox = document.createElement('div'); toastBox.className = 'toast'; toastBox.setAttribute('role', 'status'); app.append(toastBox); } toastBox.textContent = message; }
function submitForm(id, success) { const form = app.querySelector(`#${id}`); if (!form) return false; if (!form.reportValidity()) return false; if (success) toast(success); return true; }
function validateNoteForm() {
  const sections = ['symptoms', 'diagnosis', 'treatment'];
  for (const key of sections) {
    const text = app.querySelector(`[name="${key}"]`);
    const skipped = app.querySelector(`[data-section="${key}"]`).checked;
    const reason = app.querySelector(`#reason-${key}`);
    if (skipped && !reason.value.trim()) { reason.setCustomValidity('A reason is required when this section is not assessed.'); reason.reportValidity(); reason.setCustomValidity(''); return false; }
    if (!skipped && !text.value.trim()) { text.setCustomValidity('Enter this section or mark it not assessed with a reason.'); text.reportValidity(); text.setCustomValidity(''); return false; }
  }
  return true;
}

function openDialog(kind, data = {}) {
  const dialog = app.querySelector('#actionDialog'); const content = app.querySelector('#dialogContent');
  const views = {
    booking: bookingDialog, cancel: cancelDialog, reschedule: rescheduleDialog, checkin: checkinDialog, attendance: attendanceDialog,
    contactAgreement: contactAgreementDialog, proposal: proposalDialog, 'leave-request': proposalDialog,
    amendment: amendmentDialog, collection: collectionDialog, refund: refundDialog, prescriptionPrint: prescriptionPrintDialog, about: aboutDialog
  };
  const renderer = views[kind]; if (!renderer) return;
  content.innerHTML = renderer(data); dialog.dataset.kind = kind; dialog.dataset.data = JSON.stringify(data);
  const title = content.querySelector('h2'); if (title) title.id = 'dialogTitle';
  const description = content.querySelector('[data-dialog-description]'); if (description) description.id = 'dialogDescription';
  if (kind === 'booking') {
    content.querySelector('#bookDoctor').addEventListener('change', refreshBookingTerms);
    content.querySelector('#bookType').addEventListener('change', refreshBookingTerms);
    content.querySelector('#bookingBoundary').addEventListener('change', refreshBookingTerms);
    refreshBookingTerms();
  }
  const opener = document.activeElement; if (opener?.dataset) { opener.dataset.focusKey = 'dialog-opener'; dialog.dataset.opener = 'dialog-opener'; }
  dialog.showModal(); content.querySelector('input,select,button')?.focus();
  content.querySelectorAll('[data-dialog-action]').forEach(btn => btn.addEventListener('click', () => dialogAction(btn.dataset.dialogAction)));
}
function dialogShell(title, description, body, actions) { return `<form method="dialog" class="dialog-form"><div class="dialog-head"><h2>${title}</h2><button class="icon-close" aria-label="Close dialog" value="cancel" type="submit">×</button></div><p data-dialog-description>${description}</p>${body}<div class="actions">${actions}</div></form>`; }
function bookingDialog(data) {
  const canOfferFollowup = state.role === 'patient' && data.followup === true;
  const typeOptions = `<option>Consultation · INITIAL SETTING 30 min</option>${canOfferFollowup ? '<option>Follow-up · validated synthetic recommendation · INITIAL SETTING 15 min</option>' : ''}`;
  const choices = demo.doctors.filter(x => x.fee != null).map(x => `<option ${x.name === data.doctor ? 'selected' : ''}>${esc(x.name)}</option>`).join('');
  const slots = ['Sun 10:30', 'Mon 11:00', 'Tue 09:30', 'Wed 12:00'];
  return dialogShell('Book an appointment', 'Valid booking becomes Confirmed immediately after the simulated operation. Displayed choices are not reserved; current availability must be rechecked.', `<div class="form-grid">${field('Doctor', `<select class="control" id="bookDoctor" required>${choices}</select>`)}${field('Appointment type', `<select class="control" id="bookType" required>${typeOptions}</select>`)}${field('Published slot', `<select class="control" id="bookSlot" required>${slots.map(slot => `<option ${slot === data.slot ? 'selected' : ''}>${slot}</option>`).join('')}</select>`)}${state.role !== 'patient' ? field('Patient (staff booking)', '<input class="control" id="bookPatient" required placeholder="Synthetic patient name">') : ''}</div>
    <div class="subpanel"><strong>Booking window:</strong> 2 hours minimum, 30 rolling days maximum (inclusive); 5-minute grid; full duration must fit. Server time decides. No staff override.<p id="termsPreview"><strong>Terms preview:</strong> INITIAL SETTING · configurable duration and fee example.</p><label class="checkline"><input id="termsAccepted" type="checkbox" required> I reviewed the displayed start/end, type, fee and terms</label></div>${field('Boundary demonstration', '<select class="control" id="bookingBoundary"><option value="standard">Ordinary eligible-slot example</option><option value="early">10:30 now → 11:00 start (30 minutes; rejected)</option><option value="minimum">10:30 now → 12:30 start (2 hours; eligible)</option><option value="horizon">Exactly 30 × 24 hours (inclusive; eligible)</option><option value="beyond">30 days + 5 minutes (outside horizon)</option></select>', 'Illustrative fixed clock scenarios only; actual eligibility uses server time.') }<div class="demo-scenarios"><button type="button" data-scenario="conflict">Simulate conflict</button><button type="button" data-scenario="terms">Simulate changed terms</button></div><p id="bookError" class="field-error" role="alert"></p>`, `<button class="btn secondary" value="cancel" type="submit">Back</button><button class="btn primary" type="button" data-dialog-action="booking">Confirm booking (demo)</button>`);
}
function refreshBookingTerms() {
  const doctor = demo.doctors.find(item => item.name === app.querySelector('#bookDoctor').value);
  const type = app.querySelector('#bookType').value.startsWith('Follow-up') ? 'Follow-up' : 'Consultation';
  const duration = type === 'Consultation' ? 30 : 15;
  const fee = type === 'Consultation' ? doctor.fee : doctor.followupFee;
  const boundary = app.querySelector('#bookingBoundary').value;
  const boundaryText = { early: '10:30 → 11:00 is only 30 minutes from now and is not eligible.', minimum: '10:30 → 12:30 is exactly 2 hours and meets the inclusive minimum notice.', horizon: 'Exactly 30 × 24 hours is within the inclusive maximum horizon.', beyond: '30 days + 5 minutes is outside the maximum horizon.' }[boundary] || '';
  const [day, start] = app.querySelector('#bookSlot').value.split(' ');
  const [hours, minutes] = start.split(':').map(Number);
  const endMinutes = hours * 60 + minutes + duration;
  const end = `${String(Math.floor(endMinutes / 60) % 24).padStart(2, '0')}:${String(endMinutes % 60).padStart(2, '0')}`;
  app.querySelector('#termsPreview').innerHTML = `<strong>Terms preview:</strong> ${esc(type)} · ${duration} min · EGP ${fee ?? 'not configured'} (INITIAL SETTING example). Start ${esc(day)} ${esc(start)} · end ${esc(day)} ${end}. ${esc(boundaryText)} Actual duration, fee and currency require confirmed settings.`;
}
function cancelDialog(data) { const staff = state.role === 'receptionist' || state.role === 'manager'; return dialogShell('Cancel appointment', 'Check eligibility before submission. The inclusive patient cutoff is 24 hours before the original start; after cutoff, ask reception for assistance.', `<div class="subpanel"><p><strong>${esc(data.ref || 'DEMO-24091')}</strong> · Confirmed · not yet arrived</p><p>Boundary examples: exactly 24h before = eligible; 23h 59m = patient self-service denied. Late staff-assisted cancellation requires a recorded reason before consultation starts.</p></div>${field('Scenario', `<select class="control" id="cancelScenario"><option value="allowed">Patient at exact cutoff · allowed</option><option value="late">Patient 1 minute after cutoff · deny</option>${staff ? '<option value="staff">Staff-assisted late cancellation</option>' : ''}</select>`)}${staff ? field('Reason (required for late staff assistance)', '<textarea class="control" id="cancelReason" rows="3"></textarea>') : ''}<p class="muted">No cancellation fee. Patient-requested and clinic-initiated cancellations remain distinct.</p><p id="cancelError" class="field-error" role="alert"></p>`, `<button class="btn secondary" value="cancel" type="submit">Keep appointment</button><button class="btn danger" type="button" data-dialog-action="cancel">Confirm demo cancellation</button>`); }
function rescheduleDialog(data) { return dialogShell('Reschedule appointment', 'The original time and appointment stay intact if replacement fails. Self-service retains the same doctor and type and uses the cutoff measured from the original start.', `<div class="subpanel"><strong>Original:</strong> ${esc(data.ref || 'DEMO-24091')} · Sun 10:30–11:00 · Consultation · saved fee EGP 500</div>${field('Replacement time', '<select class="control" id="replacementSlot"><option>Mon 11:00–11:30 · EGP 500</option><option>Tue 09:30–10:00 · EGP 500</option></select>')}${field('Outcome scenario', '<select class="control" id="rescheduleScenario"><option value="success">Replacement slot available</option><option value="failure">Slot lost / stale original (failure)</option></select>')}<p id="rescheduleResult" class="field-error" role="status"></p>`, `<button class="btn secondary" value="cancel" type="submit">Keep original</button><button class="btn primary" type="button" data-dialog-action="reschedule">Confirm replacement</button>`); }
function checkinDialog(data) { return dialogShell('Check in patient', 'Check-in is limited to a Confirmed appointment on its clinic-local appointment date. The actual arrival time is distinct from scheduled time.', `<div class="subpanel"><strong>${esc(data.ref)}</strong> · Confirmed · Appointment date is the current clinic-local day (synthetic scenario).</div>${field('Arrival scenario', '<select class="control" id="arrivalScenario"><option value="on-date">Appointment date · eligible</option><option value="early">Before appointment date · reject</option><option value="closed">Cancelled / closed appointment · reject</option></select>')}${field('Actual arrival time', '<input class="control" id="arrivalTime" type="time" value="10:24" required>')}<p id="checkinError" class="field-error" role="alert"></p>`, `<button class="btn secondary" value="cancel" type="submit">Back</button><button class="btn primary" type="button" data-dialog-action="checkin">Record check-in (demo)</button>`); }
function attendanceDialog(data) { return dialogShell('Record attendance outcome', 'No-show may be recorded only after scheduled end and after verifying no arrival, start, or clinic cancellation. No automatic timer.', `${field('Outcome', '<select class="control" id="attendanceOutcome"><option>Checked in</option><option>No-show (after scheduled end only)</option><option>Arrived but not seen</option></select>')}${field('Reason (when known / correction)', '<textarea class="control" id="attendanceReason" rows="2"></textarea>')}<p>Check-in allowed only on the appointment’s clinic-local date for Confirmed bookings. Arrival and scheduled time are recorded separately.</p>`, `<button class="btn secondary" value="cancel" type="submit">Back</button><button class="btn primary" type="button" data-dialog-action="attendance">Apply demo outcome</button>`); }
function contactAgreementDialog(data) { return dialogShell('Record contact agreement', 'A replacement requires recorded patient agreement. A sent message does not count as agreement; failed replacement leaves clinic cancellation and contact work unresolved.', `${field('Contact outcome', '<select class="control" id="contactOutcome"><option>Patient agreed to same doctor</option><option>Patient agreed to different doctor</option><option>Patient declined</option><option>Unreachable · keep open</option></select>')}${field('Replacement slot (if agreed)', '<select class="control" id="contactSlot"><option>Available illustrative slot</option><option>Simulate lost replacement slot</option></select>')}`, `<button class="btn secondary" value="cancel" type="submit">Back</button><button class="btn primary" type="button" data-dialog-action="contact-agreement">Record outcome</button>`); }
function proposalDialog() { return dialogShell('Schedule / leave proposal', 'Doctor proposals remain pending until Manager review. Pending leave does not block availability and doctors cannot approve their own request.', `${field('Proposal type', '<select class="control"><option>Leave request</option><option>Working-time proposal</option></select>')}${field('Interval', '<input class="control" type="datetime-local" required>')}${field('Private reason (not shown to patient/reception)', '<textarea class="control" rows="2"></textarea>')}`, `<button class="btn secondary" value="cancel" type="submit">Cancel</button><button class="btn primary" type="button" data-dialog-action="proposal">Submit pending proposal (demo)</button>`); }
function amendmentDialog() { return dialogShell('Append note amendment', 'An amendment preserves the finalized original and records author, time and reason; another doctor cannot overwrite it.', `${field('Amendment reason', '<textarea class="control" id="amendReason" rows="3" required></textarea>')}`, `<button class="btn secondary" value="cancel" type="submit">Back</button><button class="btn primary" type="button" data-dialog-action="amend">Append amendment (demo)</button>`); }
function collectionDialog() { return dialogShell('Record manual collection', 'Only positive partial/full collections for completed visits; reject excess. This interface does not process a payment.', `${field('Amount (EGP example)', '<input class="control" id="collectionAmount" type="number" min="0.01" step="0.01" required>')}${field('Method label', '<input class="control" id="collectionMethod" required placeholder="Manual method label">')}`, `<button class="btn secondary" value="cancel" type="submit">Cancel</button><button class="btn primary" type="button" data-dialog-action="collection">Record in demo</button>`); }
function refundDialog() { return dialogShell('Refund / adjustment', 'Manager action only; reason required. Originals remain preserved. Negative balances or refunds exceeding collected are rejected.', `${field('Refund (EGP example)', '<input class="control" id="refundAmount" type="number" min="0.01" step="0.01" required>')}${field('Reason', '<textarea class="control" id="refundReason" rows="3" required></textarea>')}`, `<button class="btn secondary" value="cancel" type="submit">Cancel</button><button class="btn danger" type="button" data-dialog-action="refund">Apply in demo</button>`); }
function prescriptionPrintDialog() { return dialogShell('Prescription print preview · synthetic', 'This layout is an example only. No prescription has been created, finalized, released, or stored.', `<article class="print-sheet"><h3>MediCare · prototype</h3><p><strong>Patient:</strong> Synthetic demo patient</p><p><strong>Doctor:</strong> Synthetic author placeholder</p><p><strong>Issue date:</strong> Example date</p><p><strong>Instructions:</strong> [No real medication or instructions]</p><p><strong>Version/status:</strong> Example · Draft (not patient-visible)</p></article>`, `<button class="btn secondary" value="cancel" type="submit">Close</button><button class="btn primary" type="button" data-dialog-action="print">Print preview</button>`); }
function aboutDialog() {
  return dialogShell('About this prototype', 'This is a local interface demonstration, not a clinic service.', `<div class="about-copy"><p>All people, appointments, availability, clinical examples, reports and settings are synthetic. Nothing is authenticated or saved to a backend.</p><ul><li>No real appointments are booked or reserved.</li><li>No real messages are sent, and no files are uploaded or stored.</li><li>No real payments, collections, refunds or exports are processed.</li><li>Choosing a role is for demonstration only; it does not grant secure access.</li><li>Theme preference is the only value saved in this browser.</li></ul><h3>Example clinic settings</h3><p>Hours, schedules, durations, fees, currency, booking window and cutoffs are INITIAL SETTING examples only; actual clinic values have not been confirmed.</p><h3>Open decisions</h3><p>Still unresolved: team capacity and dates; integration accounts and credentials; booking concurrency and repeat submissions; secure clinical files and recovery; identity-link evidence and Manager cover; actual operating settings; and readiness for any real-patient pilot.</p></div>`, '<button class="btn primary" value="cancel" type="submit">Close</button>');
}

function dialogAction(action) {
  const dialog = app.querySelector('#actionDialog'); const kind = dialog.dataset.kind; const data = JSON.parse(dialog.dataset.data || '{}');
  if (action === 'booking') {
    const terms = app.querySelector('#termsAccepted'); if (!terms.checked) return showDialogError('bookError', 'Review and accept the current fee and terms first.');
    if (state.busy) return; state.busy = true; const btn = app.querySelector('[data-dialog-action="booking"]'); btn.disabled = true; btn.textContent = 'Checking availability…';
    const scenario = app.querySelector('[data-scenario].selected')?.dataset.scenario;
    state.busy = false;
    btn.disabled = false;
    btn.textContent = 'Confirm booking (demo)';
    if (scenario === 'conflict') { app.querySelector('#bookError').textContent = 'Conflict: this slot is no longer available. No booking was created. Refreshed alternatives: Sun 11:00 or Mon 11:00.'; return; }
    if (scenario === 'terms') { app.querySelector('#bookError').textContent = 'Terms changed since offer. Review refreshed duration/fee and confirm again; no booking was created.'; app.querySelector('#termsAccepted').checked = false; app.querySelector('[data-scenario="terms"]').classList.remove('selected'); return; }
    const boundary = app.querySelector('#bookingBoundary').value;
    if (boundary === 'early' || boundary === 'beyond') { app.querySelector('#bookError').textContent = boundary === 'early' ? 'Rejected: minimum notice is 2 hours, inclusive. No booking created.' : 'Rejected: maximum horizon is 30 rolling days, inclusive. No booking created.'; return; }
    const doctor = demo.doctors.find(item => item.name === app.querySelector('#bookDoctor').value);
    const type = app.querySelector('#bookType').value.startsWith('Follow-up') ? 'Follow-up' : 'Consultation';
    const fee = type === 'Consultation' ? doctor.fee : doctor.followupFee;
    if (type === 'Follow-up' && (!fee || doctor.name !== 'Dr. Yasmine Karim')) return showDialogError('bookError', 'No validated follow-up recommendation and configured type were found for this synthetic doctor. No booking created.');
    const reference = `DEMO-${Date.now().toString().slice(-5)}`;
    demo.appointments.unshift({ ref: reference, patient: state.role === 'patient' ? 'Mariam Hassan' : app.querySelector('#bookPatient')?.value || 'Synthetic patient', doctor: doctor.name, type, start: app.querySelector('#bookSlot').value, end: `${type === 'Consultation' ? '30' : '15'} min after start`, status: 'Confirmed', fee });
    app.querySelector('#bookError').className = 'notice success'; app.querySelector('#bookError').textContent = `Simulated confirmation: ${reference} · ${doctor.name} · ${app.querySelector('#bookSlot').value} · ${type}, ${type === 'Consultation' ? 30 : 15} min · EGP ${fee}. Saved terms would remain historical. No real appointment was saved.`;
    app.querySelector('[data-dialog-action="booking"]').disabled = true;
    app.querySelector('[data-dialog-action="booking"]').textContent = 'Confirmed in demo';
    return;
  }
  if (action === 'cancel') {
    const scenario = app.querySelector('#cancelScenario').value; const reason = app.querySelector('#cancelReason')?.value.trim() || '';
    if (scenario === 'late') return showDialogError('cancelError', 'Self-service is not available after the cutoff. Please contact reception; the appointment remains unchanged.');
    if (scenario === 'staff' && !reason) return showDialogError('cancelError', 'A reason is required for late staff-assisted cancellation.');
    dialog.close(); toast('Simulated cancellation transition; history/reminders/contact work are not actually persisted.'); return;
  }
  if (action === 'checkin') {
    const scenario = app.querySelector('#arrivalScenario').value;
    if (scenario !== 'on-date') return showDialogError('checkinError', scenario === 'early' ? 'Check-in is not allowed before the clinic-local appointment date. No change made.' : 'Only an eligible Confirmed appointment can be checked in. No change made.');
    const appointment = demo.appointments.find(item => item.ref === data.ref);
    if (appointment) appointment.status = 'Checked in';
    dialog.close(); toast(`Simulated check-in at ${app.querySelector('#arrivalTime').value}. Scheduled appointment time remains unchanged; no record was saved.`); return;
  }
  if (action === 'reschedule') {
    if (app.querySelector('#rescheduleScenario').value === 'failure') { app.querySelector('#rescheduleResult').textContent = 'Replacement failed: slot lost / original stale. Original appointment remains unchanged and active.'; return; }
    dialog.close(); toast('Simulated reschedule success: new version would retain history and replace reminder work. No real appointment changed.'); return;
  }
  if (action === 'attendance') { if (app.querySelector('#attendanceOutcome').value.startsWith('No-show') && !app.querySelector('#attendanceReason').value.trim()) return toast('Verify scheduled end and attendance first; add the verification reason in the local demo.'); dialog.close(); toast('Attendance outcome simulated only; no visit was changed.'); return; }
  if (action === 'contact-agreement') { const outcome = app.querySelector('#contactOutcome').value; if (outcome.includes('Unreachable')) { dialog.close(); toast('Contact remains open; no replacement booked and patient is not marked no-show.'); return; } if (app.querySelector('#contactSlot').value.includes('lost')) { dialog.close(); toast('Replacement slot was lost. Original clinic cancellation remains; contact work stays unresolved.'); return; } dialog.close(); toast(`${outcome} recorded in local demo only; no real contact or replacement appointment.`); return; }
  if (action === 'proposal') { dialog.close(); toast('Proposal shown as pending in demo only; availability is unchanged.'); return; }
  if (action === 'amend') { if (!app.querySelector('#amendReason').value.trim()) return toast('Amendment reason is required.'); dialog.close(); toast('Amendment appended in demo representation; original retained, no clinical data stored.'); return; }
  if (action === 'collection') { const amount = Number(app.querySelector('#collectionAmount').value); if (!(amount > 0) || amount > state.charge - state.collection + state.refund) return toast('Collection must be positive and cannot exceed the remaining charge.'); state.collection += amount; dialog.close(); return render(); }
  if (action === 'refund') { const amount = Number(app.querySelector('#refundAmount').value); if (!app.querySelector('#refundReason').value.trim()) return toast('Refund reason is required.'); if (!(amount > 0) || amount > state.collection - state.refund) return toast('Refund exceeds net collected amount; no adjustment applied.'); state.refund += amount; dialog.close(); return render(); }
  if (action === 'print') { dialog.close(); window.print(); return; }
}
function showDialogError(id, message) { const el = app.querySelector(`#${id}`); if (el) { el.textContent = message; el.setAttribute('role', 'alert'); } }
function validateDocument() { const input = app.querySelector('#documentFile'); const file = input.files[0]; if (!file) return toast('Choose a local file first. Nothing has been uploaded.'); const extOk = /\.(pdf|jpe?g|png)$/i.test(file.name); const sizeOk = file.size <= 10 * 1024 * 1024; toast(!extOk ? 'Rejected: only PDF, JPEG and PNG are permitted. No file uploaded.' : !sizeOk ? 'Rejected: file exceeds 10 MB. No file uploaded.' : 'Type and size match the prototype limit. Content inspection/storage are not implemented; no file uploaded.'); }
function validateSettings() { const form = app.querySelector('#settingsForm'); if (!form.reportValidity()) return; const horizon = Number(form.querySelectorAll('input[type="number"]')[1].value); if (horizon <= 2 / 24) return toast('Horizon must be greater than minimum notice. Demo settings not applied.'); return toast('Settings inputs validated for demonstration only. No clinic configuration changed.'); }
function printPrescription() { return openDialog('prescriptionPrint'); }

app.addEventListener('click', event => {
  const scenario = event.target.closest('[data-scenario]');
  if (scenario) { app.querySelectorAll('[data-scenario]').forEach(item => item.classList.remove('selected')); scenario.classList.add('selected'); }
});
render();
