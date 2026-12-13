# Original module integration candidate

## Test scope decision

The clinical branch has no authoring contract for allergies, private narrative, patient-entered history, a follow-up deadline, structured duration or attachment withdrawal. Remove the enhanced input/output assertions for those requirements. Retain the tests for release filtering, original treatment notes, private legacy data, wrong owners, concurrency, replacement, file validation and SQL compensation. The booking reservation test seeds a pre-existing recommendation directly to exercise compatibility. Previously withdrawn attachments must still be inaccessible. Historical migration files and stored data remain intact.

## Provenance and recovery

The release checkpoint is local branch `backup/enhanced-release-aa05589`, commit `aa055890a5d41dcca7778b7b5384723ad4e3a1a7`, tree `933729ef1eeb3ca59193e2268e4f34817f8233f3`. The same commit was on remote development. PR #4 was already merged into main at `42030120ea62c5c6e8b47131af412e0a1f51571f`. Candidate changes live in a separate worktree on `refactor/original-modules-integration`.

| Protected branch | Remote SHA observed before and during verification | Attribution from originating commits |
|---|---|---|
| Auth-branch | de1ffa09d634f3e4e226dcc8d2114dfaacf4ff3b | Manar Mohamed (`manarmohamed277`) authored the original Identity implementation in 6ea4a05. Nouran Alamir contributed doctor application changes. Adham Alkhateeb merged the branch. |
| doctors-specializations-management | 4a5490ea0336a233c96446adf7fa87cedb8474de | Nouran Alamir (`nouranalamir16`) |
| frontend | de0ac9fc8ec8a5221d594fb293c070efff943c5d | Essam Mohamed. GitHub associates the tip with `em302927-cpu`. |
| medical-records-prescriptions | cc25f366f1926d09ee20c0b4ca6d0856c4ad7329 | Ahmed-Hegazy101, including 6d96f86, 97d954b, f2f2cf1 and cc25f36. |

The first three tips are their respective merge bases with the enhanced release. The clinical branch diverged at bf5dc0072562ba1f78b0d7946ad82f9ec0eccd81. Source comparisons follow controller methods and relocated entities into MediCare.Data and MediCare.Services. The clinical tip also contains unrelated application data. Its binary is excluded.

## Authentication source of truth

Use Manar Mohamed’s commit `6ea4a05c45897f8bf16b2279deefad6cca4d8972` for Auth. It is the first parent of PR #1’s merge `de1ffa0`. The protected branch tip in the table identifies the branch for integrity checks. The pre-merge commit defines authentication ownership and the original contracts.

Manar’s patient registration method, manager controller and email service match the pre-merge implementation. Her doctor application fields work without a city. Clients can also supply the city introduced by Nouran for the doctor directory. The pending approval rule and original manager decision workflow apply to both request shapes.

Login follows Manar’s account, doctor-approval, role and JWT flow. Failed-attempt locking and a session-version claim support the shared security controls. Recovery keeps her request, resend, verify and reset workflow, including the five-minute code, one-minute resend cooldown, five-attempt limit and ten-minute reset window. The integrated recovery implementation requires a proof obtained by verifying the code, returns a uniform request acknowledgment and consumes the proof transactionally. Those differences prevent password reset using a request ID alone, account disclosure and concurrent reuse. Manager bootstrap and signing credentials come from deployment configuration.

## Comparison matrix

A denotes original source, B an optional addition, C an integrated replacement, D cross-module integration, E a safety or compatibility correction, and F independent work.

| Module | Original implementation restored (A) | Enhancements or replacements removed (B/C) | Required integration retained (D/F) | Remaining differences (E and limitations) |
|---|---|---|---|---|
| Authentication | AuthController registration, application, login and role issuance, ManagerController approval and receptionist creation, EmailService delivery, ASP.NET Identity accounts and roles | Shared manager controller no longer owns analytics and supplemental administration. Original manager and email source execute. | AdministrationController preserves reporting, account disabling and session revocation on existing routes. JWT roles drive independent APIs and React navigation. | Recovery retains hashed expiring one-time codes, anonymous responses and atomic consumption. Login limits, disabled-account checks, signing configuration and revocation protect all dependent modules. Original embedded credentials are excluded. |
| Doctors and specialties | DoctorsController list, detail, search, city and specialty filters, manager edits and deactivation. SpecializationsController manages specialties. WorkingHoursController and DoctorVacationsController manage original schedule inputs. | Integrated directory service no longer handles the ordinary HTTP doctor CRUD and search paths. | Separate scheduling, booking and assistant services consume directory or scheduling information. Available-doctor search and the availability response use authoritative booked intervals and published terms. | Public outputs omit contact details and exclude inactive users and specialties. Schedule mutations retain protection for booked capacity. The original free-form slot-duration calculation cannot account for live bookings, breaks and leave. |
| Clinical | ClinicalController, ClinicalService, ClinicalStore, MedicalRecord, amendments, clinical documents, Prescription, versions and items execute original draft/finalize/release, amendment, download, supersede, void, history and print workflows. Latest contributor patient-history query restored. | Removed extended medical history, allergy fields, private narrative authoring, separate treatment plan, follow-up issuance, structured medication duration authoring, document withdrawal and recovery utility. Print response returns the contributor version DTO. | EncounterController resolves booking references for an assigned doctor. The core routes use integer appointment IDs. FollowUpEligibility reads historical recommendation deadlines for booking. EF maps unused columns for migration compatibility. | Patient/appointment consistency checks, version identity, uniqueness conflict handling, immutable issued versions during replacement, file type/path checks and failed-write cleanup remain. Historical duration is preserved in prescription instructions on output. |
| Frontend | Original landing structure, hero, four role tiles, DoctorSummary and booking preview styling, AuthArtPanel, sidebar, role dropdown, patient overview, patient record presentation and shared theme. | Removed replacement directory-only landing and profile/directory-only patient home. Removed enhanced clinical fields from authoring and presentation. | Hooks bind directory, terms, slots, patient records, appointments and inbox to authenticated APIs. Booking uses the real confirmation dialog. Workspace routes enforce actual roles. | Demo role impersonation, synthetic times, fixed counts and simulated bookings excluded. Auth forms, doctor workspace, directory, and operational screens retain live integration. Full screen-by-screen visual parity has not been established. |

## Independent functionality and academic impact

The review branch carries forward scheduling policy, appointments, cancellation and rescheduling, leave decisions and replacement appointments, contact tasks, receptionist-assisted registration and booking, attendance, queue and consultations, finance and manual collections, reports, alerts, SignalR, reminders, email/SMS adapters, assistant, repository/unit-of-work infrastructure and CI/CD. Existing routes still protect access by role. The provider adapters require deployment credentials for live delivery.

The reduced academic deliverable supports the contributor's symptoms, diagnosis, treatment notes, amendments, versioned prescriptions and clinical documents. A rubric requiring structured allergies, medical history, internal narrative, durations as separate fields, authoring new follow-up recommendations, attachment withdrawal, or a recovery utility no longer has that demonstration. Legacy recommendations remain consumable under booking rules. Print display identifies the linked patient and doctor by ID. Historical enhanced functionality remains available at the release checkpoint.

## Verification scope

The enhanced baseline passed 135 checks in [the release CI run](https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System/actions/runs/48980621539). Original workflows include registration, doctor approval, search, released records and prescription lifecycle. Integration coverage includes appointments, finance, operations, notifications and assistant. Security and integrity checks cover role denial, ownership, concurrent writes and release filtering. No test case was deleted. The SQL harness creates its own GUID-named LocalDB database, applies the historical migrations, checks EF model compatibility and exercises development Swagger generation. No migration files changed.

### Recorded candidate results

The final Release run passed all 60 SQL integration tests and all 35 backend unit tests, including Swagger and EF model compatibility. All 40 frontend tests passed. ESLint and the production build passed. NuGet reported no vulnerable packages in the five projects, including transitive dependencies. The initial SQL run had two LocalDB connection timeouts. Both cases passed in the full rerun.

Browser verification uses a separate Chrome instance, the built React assets, Kestrel and a unique LocalDB database. Direct loopback access resolved the initial navigation failure. A second attempt encountered LocalDB connection timeouts. Enabling connection pooling in the disposable harness allowed the full registration-to-clinical-print journey to complete.

### Runtime mapping for overlapping frontend screens

| Contributor surface | Active integration |
|---|---|
| App, Shell, TopBar, role selection | Shell dispatches the authenticated role and page. The original menu only lists assigned roles. Original mock provider, fixtures, demo explanation and synthetic profile completion are excluded. |
| Patient directory and booking steps | DoctorDirectory, DoctorCard and BookingDialog use the public directory, published terms and availability. A booking confirmation requires a persisted reference. The server validates the offering and performs the final conflict check. |
| Patient appointments, profile, inbox | AppointmentWorkspace and its change dialog provide versioned API actions. AccountProfile uses the authenticated profile. NotificationsInbox supplies delivery and read state. |
| Doctor schedule, consultations, documents and prescriptions | AppointmentWorkspace, LeaveRequests, ScheduleSettings and ClinicDay provide the real visit. ClinicalWorkspace opens from the assigned encounter. ClinicalNoteEditor retains the original section labels, styling and amendment modal, using authenticated draft, amendment, finalization and release endpoints. PrescriptionEditor and the attachment form work on the same medical record. The doctor navigation no longer offers recommendation authoring. |
| Reception registration, desk, waiting, contact and collection dialogs | RegisterAndBook, ClinicDay, ContactWork and CollectionsWorkspace use actual patient, attendance and payment transitions. |
| Manager overview, reports, finance, schedule and settings | ManagerOverview, ManagerReports, CollectionsWorkspace, LeaveRequests, ScheduleSettings and ManagerStaffAdmin consume operational state. |

These rows identify screens that still differ from the frontend branch. Review the visual differences from the original role screens separately from the verified API journeys. Original team ownership of presentation precedes the independent backend operations behind those screens.

The final build passed the 12-stage Chrome-to-SQL journey. It exercised the original landing role chooser, patient registration, wrong-role denial, doctor application and manager approval, assisted booking with a stored fee and duration, waiting queue, consultation, clinical draft and release, issued-prescription replacement, patient history, print rendering and an authorized attachment download. The additional amendment check submitted the original dialog, read the amendment back as the patient and verified the original treatment notes were preserved. The harness verified zero matching databases after cleanup. Final frontend lint, all 40 tests and the production build passed after the dialog restoration. Vite emitted a bundle-size warning. Live external messaging and deployment were outside this local acceptance run. The workstation used shared runtime 10.0.15. The clean NuGet audit covers project packages, not the hosting runtime.

## Team source history on main

PR #5 integrated the tested application before Ahmed’s clinical commits were ancestors of main. The source-history merge connects his original implementation (6d96f86) and migration (97d954b) with their original commit IDs. His subsequent desk-route patch (f2f2cf1) and patient-history/startup patch (cc25f36) retain their author, author dates and exact source-file blobs as 9e776da and 0c2a6cb. The only differences between that source tip and the protected clinical tip are a machine-specific connection setting and a private uploaded file omitted from the integration history.

The history merge preserves the previously tested main tree. A separate integration commit restores Ahmed’s attendance and consultation actions. The five existing desk URLs delegate to those actions so existing clients keep working. Other runtime differences from the four source branches remain documented above. The original feature branches are the references for future changes. New module behavior should live in its owning module, with changes to contributor code limited to identified integration or correctness requirements.
