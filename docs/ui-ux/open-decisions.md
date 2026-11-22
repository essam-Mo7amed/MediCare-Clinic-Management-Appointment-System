# MediCare open decisions, source gaps and prototype limitations

## Evidence available

The workspace contains a static frontend: `index.html`, `style.css`, `script.js`, `assets/app.js`, `assets/styles.css`, and an empty `docs/ui-ux/` folder before this work. The supplied workspace includes no `MediCare - Requirements and Decisions - Team Handoff.pdf`, database proposal, Additional Deliverables DOCX, ER diagram/image, original assignment PDF, README, package scripts, ASP.NET solution/project, backend, or tests. The embedded requirements baseline is the only detailed source available here. Exact RQ acceptance criteria, UC-MC-01–23 titles/steps, POL-01–14 wording, and full SC-01–40 scenarios therefore remain unverified. No mapping text is invented; see [requirement-traceability.md](requirement-traceability.md).

## OPEN decisions from the baseline (preserved verbatim in meaning)

- **D-01 — Team capacity/dates:** no calendar commitments.
- **D-02 — Accounts and credentials:** Azure/Twilio/SendGrid/GitHub accounts, limits, test recipients and credential ownership are unknown. No integrations are configured or claimed.
- **D-03 — Booking concurrency/idempotency:** backend mechanism is unresolved. UI conflict/double-submit behavior does not prove transactional correctness.
- **D-04 — Clinical files and recovery:** private storage, upload inspection/malware controls, authorized download delivery, version retention, database+file recovery are unresolved and not implemented.
- **D-05 — Account-link verification and manager cover:** acceptable evidence for assisted account linking and who covers Manager duties during urgent absence are unresolved. The UI displays a manager identity-verification decision step without specifying acceptable evidence or creating a new authority.
- **D-06 — Initial operational settings:** actual clinic hours, schedules, per-doctor/type durations, fees and cutoffs are unknown. UI samples (Africa/Cairo, Sunday–Thursday 09:00–17:00, break 13:00–14:00, Consultation 30m, Follow-up 15m, 5m grid, 2h–30d window, 24h change cutoffs, EGP) are labeled INITIAL SETTING examples only.
- **D-07 — Real-patient pilot:** not ready to imply. Privacy, retention, clinical validation, correction cover and support must be settled first.
- **REVISIT IF (not blockers):** R-01 two-hour notice vs last-minute gaps; R-02 30-day horizon vs later follow-up; R-03 same-doctor follow-up / author-only amendments vs staff departure. These are known trade-offs, not pending approvals.

## Required documentation gaps from the initial schema proposal

The supplied baseline explicitly notes the initial ER/schema proposal is incomplete/non-final. Do not patch schema or pretend these fields exist:

1. Doctor display name, profile image/default image and description are absent from ER diagram despite RQ-005.1 requiring doctor profile presentation and supported types/fees.
2. Proposed Appointments table lacks requirement-implied version/concurrency token, duration and cancellation-cutoff snapshots, currency, cancellation cause/actor, original/replacement link and repeat-submission identifier.
3. Database document still lists an `Administrator` role and `Pending` appointment status conflicting with the approved four-role baseline and immediate-Confirmed booking. Current role/status baseline supersedes that older proposal.
4. Older API proposal uses `{doctorId,startTime,reason}` and doctor approval/rejection; that is not a faithful baseline booking contract. No API payload is assumed by this prototype.
5. Actual use-case, policy and acceptance-criteria identifier mappings are not present in the workspace; numeric ranges alone are insufficient to construct the required exact trace.

## Decisions/questions needed to make the screen designs production-specific

- Provide the authoritative Team Handoff and database/ER documents (including RQ acceptance criteria, UC title list, POL text and all SC details) so the requirement traceability crosswalk can be exact.
- Confirm real clinic address and the public doctor profile fields / default image strategy; no address, clinic identity, phone, logo or public doctor facts are supplied.
- Confirm supported currencies and actual doctor/type schedule, duration, fee, cutoff, time zone and publication horizon; no production values are populated.
- Confirm how the backend will guarantee concurrent slot booking, half-open conflict checks and repeated-submission outcomes (D-03).
- Confirm identity verification evidence and manager duty cover (D-05).
- Confirm authorized document storage/download, malware/content inspection, version retention and database/file restore procedures (D-04).
- Confirm notification preference/contact verification and operational escalation ownership; no providers have been configured (D-02).
- Confirm report definitions, source data, export sanitization and audit requirements against the absent original source details before accepting any report output.
- Confirm actual account suspension/reactivation and appointment/clinical-history behavior, account deactivation and last-active-manager safeguards before implementing real administration.

## Features that require backend implementation / verification

- Identity, authentication, tokenized recovery, verified contact, role assignment/deactivation and audit trails.
- Doctor approval, account linking, duplicate search/review and secure patient identity verification.
- Source-of-truth schedules, published slot computation, conflicts, transactional booking/rescheduling, idempotency, exact cutoffs and history.
- Appointment, Visit and clinical record lifecycles; timestamps, queue state, race prevention, correction audit and relationship-based authorization.
- Clinical draft/final/amendment and prescription/document persistence, access checks, private storage and recovery.
- Durable inbox/live refresh; Twilio/SendGrid integration, retries, delivery states and time-based reminder jobs.
- Completed visit charges, manual collections, refunds and immutable financial ledger.
- Correct reports/exports, spreadsheet formula protection, Manager authorization and data provenance.
- Clinic setting history and impact-handled updates.
- Deployment, backups, restore, monitoring, CI pipeline and release verification.

## Prototype assumptions / things not accurately represented

- All names, booking references, counts, schedule slots, reports, contact tasks, messages and account/clinical examples are synthetic placeholders; they are not real people or records.
- Static UI role selection is a demo convenience, not authentication or an authorization security boundary. Do not use for clinic operations or real patients.
- Demo operations are in-memory only, with no server clock, durable persistence, concurrency, idempotency, notifications, external provider, upload storage, exports, deployment, tests or database.
- The prototype illustrates local UI pathways and a few boundary outcomes. It does not exhaustively implement every requirement, enforce every role-state combination, or validate every concurrency race, interval boundary, correction, transaction, report formula or backend API.
- Availability shown is synthetic and cannot prove that a doctor schedule has been published/approved, or that a slot remains free.
- Password, contact, file, report and transaction screens do not call services. `localStorage` is used only for the local theme preference.
- There is no FullCalendar or Chart.js library in the repository. An accessible schedule list and textual report summary are used rather than introducing external packages in this no-build static prototype.
- No handover/release/deployment dashboard is supplied because no such operational requirement or verified service exists.
- Current design palette, type scale, spacing and visual styling are a proposal only; there is no approved brand identity. No formal accessibility audit or WCAG certification was run.

## Existing-source discrepancy / retention note

The workspace's earlier static mock showed hard-coded success/financial and message examples that could be misread as completed operations, role navigation that did not completely match the four-role baseline, and unmarked profile/demo values. The active application now uses the new prototype root with explicit demo labels. The historical markup remains in `index.html` but is hidden from the active presentation, and the old `assets/styles.css` is still linked; it was retained rather than deleting the original static scaffold. Backend, business/data, migrations, secrets and deployment files were not present and were not modified.
