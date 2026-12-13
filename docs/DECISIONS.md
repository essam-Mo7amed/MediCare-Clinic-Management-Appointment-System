# Decision register

| ID | Status and scope | Decision, evidence and owner of remaining question |
|---|---|---|
| DEC-01 | Authorized engineering direction; academic acceptance pending | Preserve React/Vite + ASP.NET Core Web API. Instructor must confirm substitution for MVC controllers/views. Planning p. 5, Design pp. 13, 54, 62, 70 |
| DEC-02 | Authorized engineering direction | Modular monolith; physical Presentation, Services, Data; explicit Repository, Unit of Work and Factory at real domain boundaries; DI and SQL Server tests. Preserve SQL history, Identity, JWT and existing rules/UI. No CQRS, MediatR or microservices. Original design conditions repository use on p. 14 and describes it on pp. 49, 54, 57 |
| DEC-03 | Authorized role set; academic mapping pending | Patient, Doctor, Receptionist, Manager. Manager performs defined administration without unrestricted clinical access. Instructor to reconcile Admin stories, optional reception and four-role diagrams. Discovery C2 |
| DEC-04 | Preferred, pending workflow approval | Immediate Confirmed after atomic validation. Requirements pp. 3, 5 and Design pp. 64, 66–67 also require/request doctor acceptance; Design pp. 9, 36, 43 assumes immediate confirmation. Reviewer must settle initial state, capacity and TC-07. Doctor registration approval remains separate |
| DEC-05 | Provisional operating defaults | Single clinic with configurable terms; five-minute grid; initial two-hour to 30-day booking window, 24-hour patient cancellation cutoff, Africa/Cairo, EGP. Clinic owner confirms actual hours, type fees/durations, currencies, cutoff for rescheduling and post-arrival staff changes |
| DEC-06 | Development baseline accepted; release target pending team review | The project owner accepted net10.0 with Microsoft packages 10.0.15 for development in the ARC-02 brief (8 December 2026). Audit and Git HEAD target .NET 8, which reached end of support 10 November 2026. Working copy has an independent .NET 10 upgrade. .NET 10 LTS support runs to 14 November 2028 with current servicing patches. Review SDK/runtime, EF tooling/provider compatibility, migration drift and host deployment before release. No upgrade is part of recovery. [Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) |
| DEC-07 | Security action pending human owners | Tracked active signing/SMTP/OTP values must be blank and supplied privately. Historical exposure requires operator rotation, expiry and verification. See PROJECT_BASELINE.md. Recovery hardening beyond configuration has separate tasks |
| DEC-08 | Boundaries set; operational choices open | Durable inbox before external dispatch; AI informational, authorized read-only access only. No AI clinical decisions or appointment changes, no online payment. FR-30 optional vs approved; reviewer decides live availability acceptance and guest policy. Providers, recipients, budget, consent, deployment accounts, retention and restore remain open |
| DEC-09 | Acceptance pending | Reviewer to confirm p95 target (500 ms vs staging <2 s), loads, browser matrix, reports, official assessment weights and deployed services. Clinic owner to confirm link evidence, Manager cover, author departure and real-patient pilot restrictions. Discovery C4, C6–C9 and open decisions D-01–07 |

Record owner, date, agreed wording and affected tests when a decision changes. The engineering brief authorizes a working direction; it supplies no instructor sign-off.

**DEC-02 implementation evidence, 8 December 2026.** ARC-02 established Web → Data. Context and migrations share one assembly and preserve their existing namespaces and mappings. Runtime and CLI discovery both passed using the default migrations assembly. ARC-03 subsequently implemented the directory read repository and explicit Unit of Work under the same decision. See [ARC-03 verification](PROGRESS.md#arc-03-verification). See [ARC-02 verification](PROGRESS.md#arc-02-verification).

**SEC-01 implementation, 8 December 2026.** The owner authorized the security contract changes above the ARC-03 parity baseline. Use Identity reset proofs and stamp-based session revocation with live role/activity checks. Preserve the seven migrations by reusing the consumed OTP digest field. Exclude personal contact details from public discovery and vacation reasons from public reads. Fresh Manager creation requires explicit opt-in and an empty user table. See [security contracts](ARCHITECTURE.md#contracts-for-ui-01) and [first-time provisioning and rotation](PROJECT_BASELINE.md#private-development-configuration). DEC-07 remains open for operator evidence.

**UI-01 session and data boundary, 9 December 2026.** The web client keeps bearer and recovery credentials in memory and requires sign-in after refresh. The initial deployment contract is same-origin /api with a Vite development proxy. Only server-issued role memberships open workspace routes. Fixture-based care and operations screens remain disconnected pending their own persistence milestones. Academic acceptance of DEC-01 and operator rotation under DEC-07 remain open.

**SCH-01, 9 December 2026.** Implemented provisional DEC-05 in a persisted single-clinic policy. Reused existing hours and whole-date vacations and added type-specific offerings and weekly breaks. Historical timestamps have unknown offsets. Preserve them and require explicit reconciliation before accepting capacity against an unresolved active reservation. Pending and Confirmed both occupy capacity; DEC-04 still requires reviewer disposition on the initial booking state. FullCalendar remains an explicit appointment-dashboard requirement. SCH-01 provides interval configuration and slot discovery without a reservation dashboard.

## BKG-01 implementation disposition

DEC-04 remains open for academic acceptance. BKG-01 implements the requested provisional immediate Confirmed state in AppointmentFactory. The original doctor confirmation/rejection requirement remains disputed. If the instructor selects Pending, both Pending and Confirmed already reserve capacity. Review the initial receipt, UI messaging and eventual transition workflow with that decision. A durable event is recorded at booking time. MSG-01 owns recipient processing and delivery.

## BKG-02 checkpoint

The project owner personally verified BKG-01 against SQL Server and accepted it. The detailed developer source walkthrough was deferred to the final review phase. DEC-04 remains provisional. BKG-02 applies the saved cancellation-hours value to patient rescheduling as directed, pending the clinic-owner disposition under DEC-05.

## OPS-01 disposition

The owner accepted BKG-02. OPS-01 preserves provisional DEC-04 and the saved policy model. Until attendance data exists, approval stops for a blocking reservation that has reached its scheduled start or lacks reliable booking data. OPS-02 owns the subsequent attendance rules. Existing direct schedule edits retain their conservative conflict guard. A clinic replacement is a new consented reservation. Ordinary consultations can use the agreed published doctor, while follow-ups remain bound to the author and eligibility rules. The five-hour execution ceiling is 90% under AGENTS.md.

## OPS-02 MVP disposition

Use the existing nullable Patient.UserId for clinic-only patients. Create no account link during assisted registration. Append enum values after historical Completed (3). Persist actor, actual timestamps, status and version using AppointmentChanges and BookingEvents within the booking transaction. Keep the existing eleven-migration schema. Show legacy outcomes without synthesizing encounter timestamps. These technical choices do not change DEC-01 or DEC-04.

### Clinical integration authorized 11 December 2026

The owner approved selective reuse of Ahmed-Hegazy101’s clinical commit 6d96f86 from origin/medical-records-prescriptions, reviewed tip f2f2cf1. Preserve all eleven historical migrations. Deployment of 20261210233101_ClinicalRecordsAndPrescriptions in other supported environments could not be established. Preserve its original migration and designer, then apply forward migration 20261211090105_ClinicalMvpCompletion using EF 10.0.15. Existing prescription rows may have unspecified duration and existing allergy status defaults to Unknown. Exclude incoming desk routes, default connection changes, package upgrades, project-file encoding changes and unrelated assets. Prior academic decisions remain open.

### FIN-01 / ADM-01 MVP disposition — 11 December 2026

Following owner authorization for Phase 3 (`FIN-01 + ADM-01` academic MVP):
- **Charge derivation:** Derive payable charges from `BookingRecord` + `Appointment.Status == Completed` without duplicating `Fee` into a separate charge header or recalculating from current offerings; persist append-only `PaymentTransactions` in migration 14 (`20261211103634_FinanceBillingPayments`).
- **Deferred scope:** Online payment gateways, taxation/insurance/payroll/expense ledgers, and manual payment refunds/reversals remain deferred outside this MVP.
- **Export implementation:** PDF 1.4 and OpenXML `.xlsx` exports are generated directly in `MediCare.Services` (`ReportExporter`) without adding external reporting dependencies. `chart.js` was added to `package.json` for Manager analytics charts.
- **Unresolved academic decisions preserved:** `DEC-01` (React presentation vs MVC views), `DEC-03` (role mapping), `DEC-04` (immediate confirmation vs doctor acceptance), `DEC-05` (clinic policy confirmation), `DEC-07` (credential rotation), `DEC-08` (notification/AI external accounts), `DEC-09` (performance/UAT targets).

### MSG-01 / AI-01 MVP disposition — 11 December 2026

Following owner authorization for Phase 4 (`MSG-01 + AI-01` academic MVP):
- **Durable notifications & SignalR:** SQL Server remains authoritative (`EventDispatches` + `Notifications` migration 15), using `NotificationFactory` for safe content creation, `NotificationBackgroundService` + `PeriodicTimer` for event/reminder polling without Redis/Hangfire/RabbitMQ, and authenticated `/api/hubs/notifications` SignalR push strictly to intended recipients (`Clients.User(userId)`).
- **External delivery & AI providers:** `SendGridOptions`, `TwilioOptions`, and `AiAssistantOptions` remain optional external-config bindings with `Skipped` delivery / explicit `FaqFallback` mode when omitted; contract verification used fake HTTP adapters without transmitting live third-party emails, SMS, or LLM traffic. Live production credentials and opt-in compliance remain under `DEC-08` / `REL-01`.
- **Unresolved academic decisions preserved:** `DEC-01`, `DEC-03`, `DEC-04`, `DEC-05`, `DEC-07`, `DEC-08`, `DEC-09`.

### FINAL-01 Integration Audit disposition — 11 December 2026

- **Personal appointment privacy in `AI-01`:** Caller-specific appointment queries execute via `LocalClinicData` (`IAppointmentStore`) without forwarding personal appointment details to external `IAiAssistantProvider` endpoints.
- **UI cleanup vs rewrite policy:** Legacy unimported Phase-0 `DemoProvider` / `demo.js` files remain disconnected from live routes and are cataloged as `P3` cleanup rather than modified during `FINAL-01`, avoiding regression risk prior to owner manual acceptance.
- **Unresolved academic decisions preserved:** `DEC-01` (React SPA vs MVC), `DEC-03` (role mapping), `DEC-04` (immediate confirmation vs doctor acceptance), `DEC-05` (policy), `DEC-07` (credential rotation), `DEC-08` (external accounts), `DEC-09` (performance/UAT targets).

## FINAL-02 and REL-01 · 12 December 2026

Release engineering uses Windows LocalDB CI, a single Windows App Service instance for the academic deployment and a dedicated Azure SQL catalog. React versus MVC, Manager role mapping, provisional booking confirmation, operating policies, credential rotation, provider consent and UAT/performance targets remain open.
