# Implementation trace
## Trying MediCare · 17 December 2026

The workspace styling release is live at https://caremediclinic.runasp.net/. The hosted directory and specialties were empty during the README review. Use [the local demo](DEMO_CLINIC.md) for the four roles. The new -Start option seeds a separate LocalDB clinic and serves the UI and API together. The seed passed and local checks returned three doctors, four specialties, four successful logins, HTTP 404 for the private manifest and HTTP 401 for anonymous clinical records. No public staff passwords or hosted test records were created.

## MonsterASP.NET release

Release packaging validates the IIS entry point, static site and absence of guide markers. Arabic test cases now live with the English versions in docs. The language test checks their IDs without including them in the production bundle. Chrome verified that the old guide route redirects home.

## Arabic workflow release

The bilingual guide shares 41 IDs with the English walkthrough. The Arabic tests check all role menus and test instructions. DemoClinicTests covers registration, approvals, schedules, visits, released clinical data, an attachment, cash and card payments, outstanding charges, leave impact and notification processing. The persistent demo is opt-in and uses its own generated LocalDB.

## Prescription print and booking verification, 14 December 2026

ClinicalWorkflowTests.ClinicalRecordsRespectEncounterOwnershipAndRelease covers the assigned doctor, another doctor, unrelated patients, a linked patient, a desk-only profile and receptionist denial. Both Chrome runs checked the names on the released print view. DeskOperationsTests.CheckInSerializesAgainstCancellationOrApprovedLeave checks that competing writes produce a single valid transition. The deadlock retry itself requires SQL Server to choose the initial read as a victim, which the test does not force.

## Gemini demo (16 December 2026)

AI-01 and T38. AssistantService prepares booking, changes and billing guidance. The Gemini demo adapter omits raw messages, roles and directory facts. GeminiDemoUsesOnlyNavigationText and ExternalAdaptersAndAssistantEnforceContractsSafetyAndFallback cover the boundary and provider wiring.

## MSG-AI (16 December 2026)

T38 covers the assistant suggestions in ClinicAssistant and routing in AssistantService. NotificationAndAssistantTests covers role guidance, billing, cancellation, recovery and local lookup boundaries. T36 covers password recovery separately. SecurityTests checks reset codes and proofs.

## Manual workflow coverage · 14 December 2026

[Manual checks](MANUAL_TESTING.md) cover T01–08 clinic setup, T09–14 patient booking, T15–25 clinic day, T26–30 finance and reports, T31–35 leave and replacement, and T36–41 access and messages. The same IDs appear in the browser guide and downloaded results. Browser marks are tester observations, independent of automated test outcomes.

The [requirements discovery ledgers](REQUIREMENTS_DISCOVERY.md#appendix-a-formal-clause-ledger) retain individual clauses, numbered stories, scenarios, source pages and contradictions. This table tracks delivery against those sources. The [audit](CURRENT_STATE_AUDIT.md#appendix-c-action-by-action-api-inventory) identifies verified API subsets at 00a6802. Update the row when a test changes its evidence.

| Requirements | Implementation/evidence | Open tasks |
|---|---|---|
| FR-01, FR-08; RQ-001–004 | SQL-backed registration, login, doctor approval, receptionist provision and one manager denial verified in audit §11. Demo forms, link/lifecycle and recovery gaps | SEC-01, UI-01, OPS-02, ADM-01 |
| FR-02/04; RQ-005–007, 013–014 | API hours/vacations, published offerings/breaks, leave impact, clinic cancellations and agreed replacements verified on SQL Server and browser | OPS-02 (attendance), MSG-01 (dispatch) |
| FR-03; RQ-008–012 | Patient booking, agreed terms, atomic event and ownership checks verified on SQL Server. Initial status is provisional under DEC-04 | BKG-02, DEC-04 |
| FR-05/06; RQ-015–021 | Demo attendance, clinical, follow-up and print screens. No clinical persistence/ownership guarantee | OPS-02, CLN-01/02 |
| FR-07; RQ-022/023 | Demo inbox, OTP SMTP unrelated to appointment delivery | MSG-01 |
| FR-09; RQ-024–026 | Completed-visit billing (`BookingRecords` + `PaymentTransactions`), manual partial/full payments, real SQL dashboard + Chart.js, Manager user/receptionist administration, PDF & formula-safe `.xlsx` exports verified on SQL Server and browser | Deferred: online gateway, refunds/reversals, tax/payroll/ledgers |
| FR-24–30 | Assistant absent; read-only availability approval differs across sources | AI-01, DEC-08 |
| NFR-01–04, 07–11; RQ-027 | Baseline builds and helper tests are distinct from clinical privacy, accessibility, performance, resilience and UAT | REC-01, SQL-backed slice tests, SEC-01, REL-01 |
| NFR-05/06, Design pp. 49, 54, 57 | React prototype and single API assembly, architecture extraction planned | ARC-01/02/03, domain slices, REL-01 |

See PROGRESS for the latest runnable-baseline checks. REC-01 repairs frontend build/render and configuration hygiene only.

**REC-01 verified, 8 December 2026.** The dev browser opened both repaired dialogs, both frontend build modes passed, lint was clean and all 29 existing tests passed. The net10 working host built cleanly and served the isolated SQL-backed directory and authenticated Manager checks. Physical extraction, production credential rotation and product-level clinical/booking acceptance remain open. See [verification results](PROGRESS.md#rec-01-verification).

## ARC-01 regression evidence

**8 December 2026.** All eight [regression tests](../tests/MediCare.IntegrationTests/ClinicRegressionTests.cs) passed on both runs against SQL Server LocalDB. Each row corresponds to one test.

| Plan coverage | Verified behavior |
|---|---|
| ARC-01 migration history | Seven exact IDs discovered and applied in order, zero pending. Applying again preserved the history and manager row. |
| ARC-01 model parity | Runtime SQL Server model reported no pending model changes against the migration snapshot. |
| Identity and specialization | Bootstrap seeded the roles and manager membership. Manager login issued a usable token and the specialization created through the API existed in SQL. |
| Invalid patient registration | Mismatched password confirmation returned HTTP 400 with a field error. Neither a user nor a patient profile was written. |
| Patient registration and role boundary | Registration persisted the linked profile. Login succeeded, and the patient received HTTP 403 on the manager application list. |
| Doctor application, approval and directory | The pending doctor was absent from the directory and login returned 403 without a token. Anonymous and patient approvals returned 401 and 403 respectively and left privileges and review state intact. Manager approval persisted the reviewer and timestamp, enabled login and made the doctor publicly visible. |
| FR-02/04 scheduling | Saved hours produced 09:00–09:30 and 09:30–10:00. A saved vacation covering that date removed both slots and marked the date unavailable. |
| Receptionist provisioning | Manager provisioning persisted the account. Login returned only the Receptionist role. |

The 401 and 403 results above are expected access controls. These tests cover the listed directory and availability contracts. The privacy finding on free-text vacation reasons remains open in CURRENT_STATE_AUDIT.md §12. See [progress](PROGRESS.md#arc-01-verification) for the isolation and build checks.

## ARC-02 data-layer evidence

| Requirement | Verification on 8 December 2026 |
|---|---|
| NFR-05/06, Design pp. 49, 54, 57, DEC-02 | Physical net10.0 Web → Data reference. The Data library contains the Identity and domain model, context and migration history. The dependency graph builds with zero warnings and errors. Services extraction remains scheduled for ARC-03. |
| ARC-02 schema and data continuity | The 15 migration-related files matched their original working-copy byte hashes. EF CLI and the regression suite found seven historical migrations and no model drift. Fresh schema/history matched the baseline. The populated database retained all table identities, history rows and three synthetic records. |
| ARC-01 behavior through the extracted host | All eight existing SQL-backed tests passed with their original assertions, covering the identity, authorization, public directory and scheduling scenarios above. Frontend lint, 29 tests and production build passed. |

See [verification details](PROGRESS.md#arc-02-verification) and [targeted EF commands](ARCHITECTURE.md#ef-tooling-after-arc-02).

## ARC-03 directory and persistence evidence

| Requirement | Implemented subset and verification |
|---|---|
| DEC-02, NFR-05/06, Design pp. 49, 54, 57 | Web → Services and Data; Data → Services. All six public DoctorsController reads use the service and projected repository. The scoped EF Unit of Work passed commit and rollback tests with independent SQL reads. Other controllers and the manager doctor writes retain direct persistence access. |
| FR-02/04, RQ-005–007, 013–014 | SQL-backed directory tests cover approved/active visibility, detail JSON, name/city/specialization filters, empty results, interval coverage, vacation and booking conflicts. Five unit cases verify local-time validation boundaries. Schedule publication, clinical privacy, booking concurrency and browser/API integration have separate acceptance criteria. |

See [ARC-03 verification](PROGRESS.md#arc-03-verification) for the commands and observed results.

## SEC-01 security evidence

| Requirement | Verification |
|---|---|
| Account lifecycle and role boundaries | Valid login, temporary lockout/expiry, inactive account and removed Manager membership exercised on SQL-backed users. Existing anonymous and wrong-role regression tests passed. Bootstrap preserved a matching ordinary user's sole Receptionist membership. |
| Recovery abuse controls | A controlled mailbox verified generic acknowledgement, suppressed duplicate sends, a shared three-send account limit, expired/exhausted OTPs, and an HTTP 429 shared across recovery routes. |
| Recovery authorization and revocation | Required independent Identity proof, cross-account rejection, expiry, atomic single-use under concurrent submission, replay rejection, successful new-password login and old-session rejection verified on LocalDB. |
| Directory and staff privacy | Public directory exact-object regression updated for the five public fields. Vacation test persisted a private reason and confirmed that the anonymous JSON omitted it. |

The remaining external acceptance item is rotation of previously exposed credentials. See [verification](PROGRESS.md#sec-01-verification).

## UI-01 evidence

| Requirement | Implemented and verified subset |
|---|---|
| Identity and role boundaries | Patient registration and sign-in through React, persisted profile and role in SQL, denied Manager deep link, logout and refresh protection. The manager queue uses the bearer token and handles denied sessions. |
| Doctor application and discovery | Doctor applied through React using an active specialization. Pending access was denied. Manager approval enabled doctor sign-in and public visibility. Name, city and specialization filters combined on real results. Details omit personal contact information. |
| SEC-01 recovery | React requested an OTP, retained the request handle for resend, exchanged the code for a proof, reset the password, and signed in with the new password. Browser verification used a loopback-only test mailbox. |
| Availability | Two half-hour slots from persisted working hours appeared for the chosen date. No reservation or price was fabricated. Scheduling consistency and booking persistence remain SCH-01 and BKG-01. |

See the [browser and SQL verification record](PROGRESS.md#ui-01-verification).

## SCH-01 scheduling evidence

| Scope | Evidence |
|---|---|
| FR-02/04, RQ-005–007 and 013–014 | SQL-backed published offerings, active/approved visibility, working intervals, breaks, inclusive vacations and exact-duration range discovery. Service tests cover adjacent intervals, cutoff instants and Cairo DST. Manager, own-doctor and public views exercised through real React and SQL. |
| DEC-04/05, appointment terms | Persisted decimal(12,2) fee and currency per doctor/type. Consultation and follow-up take their duration from saved terms. A legacy Pending/Confirmed reservation with unresolved instants blocks edits. Patient capacity, eligibility and immutable booking snapshots remain BKG-01/clinical work. |
| Migration continuity | Seven original IDs and their files retained. The additive SchedulingTerms migration preserves historical wall times and adds nullable canonical UTC columns. |

See [SCH-01 verification](PROGRESS.md#sch-01-verification).

## BKG-01 evidence

FR-03 and RQ-008–012 now have a patient-owned consultation creation path. BookingTests exercises protected API writes and receipt reads, consent, authoritative terms, unavailable intervals, rollback and overlapping requests on LocalDB. AppointmentFactoryTests covers consultation and follow-up construction. Browser-to-SQL evidence is in PROGRESS. The published consultation fee and policy survive as booking-time snapshots.

Doctor confirmation/rejection remains disputed under DEC-04. Follow-up recommendations depend on CLN-01, notification delivery on MSG-01 and patient appointment history, cancellation and rescheduling on BKG-02.

## BKG-02 partial implementation

Patient ownership, history, saved cutoff, same-doctor/type replacement, concurrent capacity protection, atomic version events and original-response replay are implemented in the backend. AppointmentManagementTests and AppointmentDeadlineTests cover these contracts. UI, FullCalendar and browser-to-SQL acceptance must be verified before closing FR-03 / RQ-008–012. The source conflict over doctor confirmation remains open under DEC-04.

The resumed BKG-02 pass connected real patient lists/details/history and change dialogs, operational overview filters, and the Doctor day/week calendar with a list alternative. Changes follow the saved cutoff and same-doctor/type policy. Role-scoped SQL tests cover date ranges, legacy values, pagination, receptionist restrictions and exact cutoff enforcement through HTTP. See PROGRESS for browser acceptance and milestone status.

## OPS-01 leave and contact evidence

RQ-013/014 and SCH-02 map to `LeaveService`, `LeaveStore` and the doctor/Manager leave screens (`LeaveRequests.jsx`). `LeaveImpactTests` and `LeaveOperationsTests` exercise review freshness, half-open boundaries, protected approval, clock and role guards, no self-approval, competing booking/reschedule/cancel/duplicate-approval writes, forced persistence rollback, private reason exclusion across public/patient/contact views, and withdrawal without resurrecting cancellations. `SC-22/23` map to `ContactService`, `ContactStore` and the receptionist `ContactWork.jsx` screen: `Unreachable` stays open, `Declined` closes, lost slots and forced attempt failure preserve the open task, concurrent staff resolution serializes cleanly, and only an explicitly agreed booking resolves the task with a distinct linked replacement (`ReplacementBooked` event). Patients view `ClinicCancelled` history and linked replacement/original references via `/api/contact-tasks/related/{reference}`.

Full verification on 10 December 2026 passed 45 SQL integration tests, 16 backend unit tests, 40 frontend tests (101 total), lint, Vite production build, 10-to-11 populated LocalDB upgrade parity (`20261209221833_DoctorLeaveImpact`), and all 15 browser-to-SQL acceptance steps against a disposable LocalDB database. MSG-01 owns notification dispatch; OPS-02 owns check-in, queue and attendance. See [PROGRESS](PROGRESS.md#ops-01-verification--10-december-2026).

## OPS-02 MVP · reception and attendance

Reception registration/booking and FR-05/06 attendance map to DeskController, ClinicPatientService, ClinicDayService, AttendanceService, the focused IDeskPatientStore/IDeskVisitStore adapters and BookingService. React separates registration/booking (RegisterAndBook) from day and queue work (ClinicDay). Receptionist-only GET/POST /api/desk/patients and POST /api/desk/patients/{id}/bookings expose lookup, creation and consented booking. GET /api/desk/visits accepts date and waiting filters for Receptionist/Manager or the authenticated doctor's own schedule. POST /api/desk/visits/{reference}/{action} requires expectedVersion. The controller translates route names to typed AttendanceAction values. Reception actions are check-in, no-show and arrived-not-seen. Doctor actions are start and complete. Visit events retain the assigned patient, acting identity through history, actual times, and before/after receipts. Release of clinical records belongs to CLN-01. See PROGRESS for verification status.

OPS-02 verification passed all 50 integration, 16 unit and 40 frontend tests, plus a full 12-step browser-to-SQL journey. DeskOperationsTests covers duplicate registration, independent staff idempotency and capacity conflicts, local-day check-in, version/ownership checks, ordered queues, consultation exclusion, failure rollback, both attendance outcomes and races with leave approval or patient cancellation. The populated-schema preservation check runs in LeaveOperationsTests. No schema migration was required. After separating the patient, day-query and attendance services/adapters and splitting the React screens, the same full automated suite passed again with existing routes and response contracts unchanged.

### CLN-01 / CLN-02 implementation evidence

FR-05/06 and RQ-015–021 map to ClinicalController, ClinicalService, ClinicalStore, ClinicalModel, FollowUpEligibility, ClinicalWorkspace, PrescriptionEditor, PatientRecords and PrescriptionPrintDialog. ClinicalWorkflowTests exercises linked and clinic-only care, assignment, denial, release, internal-note redaction, immutable finalization, concurrent creation, version-bound prescription replacement, document release/withdrawal and follow-up booking. The clinical browser journey starts from the accepted OPS-02 queue, uses the original desk URLs and checks persisted relationships, print output and downloaded file bytes. See PROGRESS for actual verification results.

### FIN-01 / ADM-01 evidence

FR-09 and RQ-024–026 map to `FinanceController`, `FinanceService`, `FinanceStore`, `FinanceModel`, `ManagerController`, `AdminReportService`, `AdminAnalyticsStore`, `ReportExporter`, `CollectionsWorkspace.jsx`, `PatientBilling.jsx`, `ManagerStaffAdmin.jsx`, `ManagerOverview.jsx` (`ChartCanvas.jsx`), and `ManagerReports.jsx`. `FinanceAndReportTests` and `FinanceAndAdminTests` verify saved-fee immutability, ineligible outcome rejection, `Unpaid`→`PartiallyPaid`→`Paid`, idempotency replay, concurrent overpayment serialization via `sp_getapplock`, cross-patient and role denial, clinical data exclusion, `UI-FIX-01` receptionist provisioning, last-Manager protection, disabled-staff JWT revocation, SQL dashboard reconciliation, and PDF/`.xlsx` exports with formula-injection escaping. See [PROGRESS](PROGRESS.md#fin-01--adm-01-mvp-verification--11-december-2026).

### MSG-01 & AI-01 verification evidence

FR-10 (`MSG-01` notifications/reminders/SignalR) and AI informational assistant (`AI-01`) map to `NotificationsController`, `NotificationHub`, `NotificationBackgroundService`, `NotificationFactory`, `NotificationProcessor`, `NotificationStore`, `NotificationModel`, `SendGridEmailAdapter`, `TwilioSmsAdapter`, `AssistantController`, `AssistantService`, `OpenAiAssistantProvider`, `NotificationProvider.jsx`, `NotificationsInbox.jsx`, `TopBar.jsx`, and `ClinicAssistant.jsx`. Unit and SQL integration tests (`MediCare.UnitTests/NotificationAndAssistantTests.cs` and `MediCare.IntegrationTests/NotificationAndAssistantTests.cs`) plus headless Chrome Browser-to-SQL verification verify factory content safety, deduplication across retries, bounded retry resilience, `TimeProvider` 24-hour reminder generation, stale/expired reminder exclusion, SignalR WebSocket recipient isolation, cross-patient 404 isolation, `FaqFallback` mode, and `SafetyGuard` rejection of diagnosis/prescribing/secrets/SQL/mutations. See [PROGRESS](PROGRESS.md#msg-01--ai-01-mvp-verification--11-december-2026).

### FINAL-01 Academic Requirements Coverage Matrix (11 December 2026)

| Requirement / Stack Item | Classification | Current Implementation & Evidence |
|---|---|---|
| Physical N-Tier Architecture (Presentation / Services / Data) | Implemented and verified | `DepiProject` → `MediCare.Services` / `MediCare.Data`; `MediCare.Data` → `MediCare.Services`. Release build clean across all 5 projects. |
| Repository Pattern & Unit of Work | Implemented and verified | `IReadRepository`, `EfReadRepository`, `IUnitOfWork`, `EfUnitOfWork`, plus domain stores (`BookingStore`, `ClinicalStore`, `FinanceStore`, `NotificationStore`). |
| Factory Pattern (`AppointmentFactory`, `NotificationFactory`) | Implemented and verified | `AppointmentFactory` & `NotificationFactory` unit/integration tested for consultation/follow-up terms & safe role-specific notification drafts. |
| Dependency Injection | Implemented and verified | Scoped stores/services & singleton adapters registered in `Program.cs`. |
| ASP.NET Core Identity + JWT & Security Stamp Revocation | Implemented and verified | Live DB checks (`SessionValidation`) across HTTP and SignalR + manager deactivation tests. |
| SignalR Real-Time Notifications | Implemented and verified | `/api/hubs/notifications`, `Clients.User(userId)` isolation, WebSocket test + Chrome UI update. |
| FullCalendar.js Doctor Calendar | Implemented and verified | `DoctorCalendar.jsx` lazy-loaded inside Doctor `My schedule`. |
| Chart.js Manager Analytics | Implemented and verified | `ChartCanvas.jsx` wired to real SQL aggregates in `ManagerOverview.jsx` & `ManagerReports.jsx`. |
| Bootstrap 5 + Dark/Light Themes | Implemented and verified | `bootstrap` 5 CSS overrides (`src/styles/bootstrap-overrides.css`), custom CSS tokens, `ThemeToggle.jsx`. **Responsive refinement** deferred as `P2`. |
| SendGrid Email & Twilio SMS Adapters | Implemented but requires external configuration | HTTP adapters (`ExternalProviders.cs`) + `Skipped`/retry logic contract-verified with fake handlers; live accounts & keys pending (`DEC-08`). *(SMTP password recovery uses `EmailService` cleanly.)* |
| Informational AI Assistant | Implemented; LLM requires external configuration | `SafetyGuard`, `LocalClinicData`, & deterministic `FaqFallback` verified; `OpenAiAssistantProvider` contract-verified via fake HTTP handler pending API key (`DEC-08`). |
| PDF & Excel Reports | Implemented and verified | `ReportExporter` generates native PDF 1.4 and OpenXML `.xlsx` with formula-injection escaping (`AdminAnalyticsStore`). |
| Responsive Design & Accessibility Polish | Partially implemented (`P2`) | Core grids/cards responsive (`BottomNav` mobile drawer); dedicated mobile/contrast/a11y pass deferred to UI refinement phase. |
| React SPA vs MVC Razor Views (`DEC-01`) | Requires instructor approval | Production UI uses React + Vite calling ASP.NET Core Web API (`DEC-01` preserved open). |
| Immediate Booking Confirmation vs Doctor Acceptance (`DEC-04`) | Requires instructor approval | `AppointmentFactory` confirms validated bookings immediately while holding capacity (`DEC-04` preserved open). |
| Azure Cloud Deployment & CI/CD Pipelines | Missing / Deferred (`REL-01`) | Outside academic functional MVP scope; planned under deployment/release phase (`REL-01`). |
| Online Payment Gateway / Insurance / Payroll Ledgers | Deferred optional enhancement | Excluded from academic MVP scope (`FIN-01` covers manual cash/card/transfer collections). |

## FINAL-02 and REL-01 · 12 December 2026

Release delivery evidence is split between the local SQL/SignalR tests, GitHub Windows verification and separately authorized Azure smoke tests. See RELEASE.md and the owner manual guide.

## React/backend route audit · 15 December 2026

The current controller, DTO, service-contract and frontend caller inventory is maintained in [API_FRONTEND_MAPPING.md](API_FRONTEND_MAPPING.md). This session added a dedicated role-routed Assistant workspace, Manager specialization/doctor profile administration, WorkingHours and DoctorVacations update callers, patient booking receipt details, and explicit clinical record detail calls. The current merge conflicts block end-to-end verification; see [PROGRESS](PROGRESS.md#endpoint-to-frontend-audit-and-focused-ui-integration--15-december-2026). Source endpoints still lacking a matching screen call are explicitly marked `Needs Wiring` in the mapping rather than inferred as complete.
