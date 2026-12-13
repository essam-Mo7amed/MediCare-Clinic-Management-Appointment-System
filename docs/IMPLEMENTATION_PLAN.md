# Seven-day implementation plan

Day numbers are sequencing targets. Priority P0 protects a runnable, secure academic demonstration; P1 completes documented workflows. Priority does not waive scope. “Conditional” means an external service, policy or assessment choice requires confirmation. For each task, include the named check and record observed results in PROGRESS and TRACEABILITY.

| ID / priority / target | Dependencies | Affected modules | Acceptance criteria | Required tests or evidence |
|---|---|---|---|---|
| REC-01 P0 D1 | Audit, discovery | React dialogs/reports, host settings, docs | Working dev and production frontend, clean lint, externalized secrets, migration and dependency files preserved | Dev smoke, production bundle, existing Vitest, backend build, safe config inspection |
| ARC-01 P0 D1–2 | REC-01 | Web host, new backend integration tests, isolated SQL Server | Fixture reproduces original seven migrations and prior working auth/directory/availability with synthetic data | Fresh schema, pre-existing DB, manager login, patient 403, doctor approval, 2→0 slots on vacation; detect model drift |
| ARC-02 P0 D2 | ARC-01 | New Data project, Model, migrations, Program, solution | Physical data assembly discovered by runtime and tooling; no SQL schema/data change | Fresh migration, migrated clone zero pending/reapplied IDs, row preserved, API parity |
| ARC-03 P0 D2 | ARC-02 | New Services and unit tests, Data repositories, host DI, DoctorsController | First directory slice through explicit service and repo; other routes remain operational | DTO/filter parity, active/approved visibility, SQL translation, dependency-direction/build |
| SEC-01 P0 D1–3 | REC-01; operator access for rotation | Identity, configuration, auth/manager handlers | Rotate exposed keys externally; harden reset proof/consumption, uniform recovery response, throttling, login/deactivation and bootstrap policy | Isolated SQL happy/negative/reset replay, wrong-role, inactive session and mailbox-sink tests; rotation receipt |
| UI-01 P0 D2–3 | ARC-01, DEC-01 direction | React auth/directory, Identity API, HTTP configuration | Real login, authorized role navigation, public search and availability, clear loading/denial/error states | Browser registration/login/search plus invalid input, expired token, wrong-role API denial |
| SCH-01 P0 D2–3 | ARC-03, DEC-05 settings | Services/Data, directory, hours/vacations, Manager and Doctor UI | Published doctor types, configured fees/durations/clinic timezone, breaks, eligible full intervals, no public leave reasons | SQL projection/timezone and boundary tests; browser published/unpublished filters |
| BKG-01 P0 D3 | SCH-01, UI-01, DEC-04 workflow | Booking UI/API, Services factory/UoW, Data, outbox | Atomic booking, snapshot, unique reference, idempotency, one eligible follow-up; real committed status | Independent SQL transactions race on patient and doctor, replay vs changed payload, touching intervals, changed fee, browser confirmation |
| BKG-02 P0 D4 | BKG-01 | Patient/operational lists, history, reminders | Own list/history and authorized cancel/reschedule with saved cutoff; failed move leaves original intact | SQL rollback, stale version, boundary, other patient denial, reminder supersession |
| OPS-01 P1 D4 | BKG-02 | Doctor proposals, Manager review, reception contact | No self-approval; fresh impact snapshot, atomic block/cancel, explicit agreement for linked replacement | Concurrent impact change, in-progress preservation, unreachable/declined/lost-slot cases |
| OPS-02 P0 D4–5 | UI-01, BKG-01; evidence policy for linking | Reception registration/booking, attendance, clinical schedule | Duplicate review, safe account linking, local-day check-in, queue, distinct no-show/arrived-not-seen, one active consult | Browser assisted journey, SQL competing transitions, late boundaries, role-specific corrections |
| CLN-01 P0 D5 | OPS-02 | Clinical Services/Data, doctor editor, patient released records | Own assigned encounter, author-only draft and amendment, prescription finalize/print/version, linked recommendation | Two patients/doctors, deny staff and wrong owner, preserve originals, follow-up reservation/release |
| CLN-02 P1 D5–6 | CLN-01, storage/retention decision | Clinical documents, private storage, downloads | Validated inspected files, authorized per-resource release/read, version retention and recovery | Wrong type, oversized file, unauthorized download, withdrawal and isolated restore drill |
| MSG-01 P1 D5–6 | BKG-01 | Inbox/worker, SignalR, email/SMS adapters and channel factory | Durable recipient event precedes dispatch; retry/reconcile current eligible messages; failures visible | Duplicate event, provider failure, stale reminder, opted-out recipient, scoped refresh; live provider evidence conditional on accounts |
| FIN-01 P1 D5–6 | OPS-02 | Charges/ledger, reception collections, Manager adjustments | One completed charge; positive partial collections, authorized audited refund/reversal; originals preserved | SQL concurrent excess/refund and duplicate, 500/300/100 example, authorization |
| ADM-01 P1 D6 | SCH-01, BKG-02, FIN-01 | Admin roles, settings, reports/exports | Authorized history-safe administration; filters and safe PDF/Excel reconcile to persisted values | Last-manager guard, stale settings, zero denominator, exported totals and formula-text checks |
| AI-01 P0 D5–6 | UI-01; provider credentials; DEC-08 for live data | React chat, host and Services provider adapter | Informational navigation/FAQ, limitations, fallback, no autonomous diagnosis/prescribing or mutation; approved read-only lookups enforce authorization | Provider stub and authorized test provider, timeout/rate limit, sensitive-data exclusion and read-only access |
| REL-01 P0 D6–7 | Delivered slices, DEC-01/03/04/09 | Build pipeline, test suite, operator/user docs, academic evidence | Reproducible build, reviewed migrations, tested access, documented deployment/restore, measured performance and browser/UAT results, diagrams/demo aligned with delivered scope | SQL concurrency, critical/high UAT per Design pp. 66–67, actual load report, responsive/keyboarding, staging smoke and rollback drill |

**Deferred by design**: online payments, autonomous medical decisions, AI appointment mutation, native mobile, video and hospital integrations. Microservices, CQRS and MediatR are outside this engineering baseline. Optional enhancements include persistent chatbot conversation history and advanced dashboards beyond agreed reports. Live cloud/channel deployment depends on account access. Any deadline-driven deferral of a documented P0/P1 behavior needs an explicit owner/reviewer disposition; a demo fixture is not delivery.

## BKG-02 execution checkpoint

Backend changes and additive history migration are in the development working tree. Complete the acceptance checks in PROGRESS before marking the milestone done. The accepted BKG-01 baseline tree, including its then-untracked files, is available locally at refs/checkpoints/bkg01-01f3fccb77. This checkpoint does not change branch history.

BKG-02 completed after authorized continuation. All 93 automated tests and the thirteen-step browser/SQL journey passed. OPS-01 is ready for separate authorization under the provisional lifecycle decisions.

## OPS-01 execution checkpoint

OPS-01 implementation and full verification completed on `development` (base `627f425`). Release build passed with 0 warnings/errors; 101 automated tests passed (45 SQL integration, 16 backend unit, 40 frontend Vitest); frontend lint and production build passed; fresh 11-migration install and populated 10-to-11 upgrade parity passed with zero pending model changes; and the 15-step browser-to-SQL acceptance journey passed against a disposable LocalDB catalog. `MediCare_ManualDev` remains untouched. OPS-02 must not begin without separate owner authorization.

## Owner-approved remaining MVP roadmap · 10 December 2026

The reviewer accepted OPS-01. Owner manual verification of OPS-01 is in progress. The five phases below supersede the remaining sequencing above and retain its academic trace IDs.

| Phase | Scope |
| --- | --- |
| 1 · OPS-02 | Reception patient lookup, clinic-only registration and duplicate review, consented assisted booking, check-in, scheduled-time queue, assigned doctor start/completion and two distinct attendance outcomes. |
| 2 · CLN-01 / CLN-02 | Symptoms, diagnosis, treatment, notes, medical history and allergies, prescriptions and printing, patient access to released records, secure attachments. |
| 3 · FIN-01 / ADM-01 | Manual payments, outstanding balances, staff/user administration, dashboard, Chart.js, PDF and Excel reporting. |
| 4 · MSG-01 / AI-01 | Durable in-app notifications, basic SignalR, reminders, SendGrid and Twilio, informational chatbot with safety boundaries. |
| 5 · Final integration / REL-01 | Manager Receptionist provisioning UI, responsive design and accessibility, regression, Azure and CI/CD, documentation, owner manual tests and developer walkthrough. |

Only Phase 1 is authorized here. Advanced account linking, duplicate reconciliation/merge, attendance corrections and reversals, queue priorities, automatic reassignment and sophisticated operational reports are deferred. Instructor disposition of DEC-01 and DEC-04 remains open.

Phase 1 (OPS-02 MVP) passed automated and browser-to-SQL verification. Phase 2 is ready for owner authorization. See PROGRESS for evidence and HANDOVER for the local checkpoint.

### Phase 2 clinical integration · 11 December 2026

The project owner authorized selective clinical integration. The Services/Data core is adapted from 6d96f86. Phase 2 delivers assigned encounter editing, releases, real patient printing, private attachments and single-reservation follow-up eligibility. Verification and milestone status are recorded in PROGRESS and HANDOVER. Finance and administration require separate owner authorization.

### Phase 3 · FIN-01 + ADM-01 MVP · 11 December 2026

Completed under owner authorization on `development` (`bf5dc00` + `cln-mvp`): completed-visit billing (`PaymentTransactions` migration 14), partial/full manual payment recording with concurrency & idempotency protection, `PatientBilling`, `CollectionsWorkspace`, `UI-FIX-01` Receptionist creation UI, user activation/deactivation with last-Manager protection, real SQL dashboard (`ManagerOverview.jsx` + `chart.js`), and PDF/XLSX exports (`ManagerReports.jsx`).

### Phase 4 — MSG-01 + AI-01 MVP (11 December 2026)

Completed under owner authorization on `development` (`bf5dc00` + `fin-adm-mvp`): durable event dispatch (`EventDispatches` & `Notifications` migration 15), explicit `NotificationFactory`, background processing (`NotificationBackgroundService` + `NotificationProcessor` with bounded retry & 24-hour clock-controlled reminders), authenticated SignalR `/api/hubs/notifications`, configurable `SendGridEmailAdapter` & `TwilioSmsAdapter`, `NotificationsInbox.jsx` + header unread bell, `AssistantController` / `AssistantService` with safety boundaries, `OpenAiAssistantProvider` + explicit `FaqFallback` mode, and `ClinicAssistant.jsx`.

### FINAL-01 — MVP Integration Audit & Owner Readiness (11 December 2026)

Completed workspace/navigation audit across all four roles, eliminated remaining Patient `profile`/`access` placeholder text via live `AccountProfile.jsx`, hardened `AssistantService` (`LocalClinicData` keeps caller appointments out of external LLM payloads), added SignalR session-revocation & disabled-provider integration assertions, reconciled academic traceability & `P0`–`P3` UI backlog (`docs/UI_BACKLOG.md`), and published `docs/MANUAL_ACCEPTANCE_GUIDE.md`. Focused P2/P3 UI refinement, external live smoke tests (`DEC-08`), and Azure/CI/CD deployment (`REL-01`) await separate owner authorization.

## FINAL-02 and REL-01 · 12 December 2026

FINAL-02 source is preserved. REL-01 introduces same-origin packaging and a manual protected Azure deployment job. Hosted acceptance is pending a dedicated Azure target.
