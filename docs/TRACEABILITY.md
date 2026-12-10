# Implementation trace

The [requirements discovery ledgers](REQUIREMENTS_DISCOVERY.md#appendix-a-formal-clause-ledger) retain individual clauses, numbered stories, scenarios, source pages and contradictions. This table tracks delivery against those sources. The [audit](CURRENT_STATE_AUDIT.md#appendix-c-action-by-action-api-inventory) identifies verified API subsets at 00a6802. Update the row when a test changes its evidence.

| Requirements | Implementation/evidence | Open tasks |
|---|---|---|
| FR-01, FR-08; RQ-001–004 | SQL-backed registration, login, doctor approval, receptionist provision and one manager denial verified in audit §11. Demo forms, link/lifecycle and recovery gaps | SEC-01, UI-01, OPS-02, ADM-01 |
| FR-02/04; RQ-005–007, 013–014 | API hours/vacations and 2→0 slots verified. Missing publication, impact and agreed replacement | ARC-03, SCH-01, OPS-01 |
| FR-03; RQ-008–012 | Patient booking, agreed terms, atomic event and ownership checks verified on SQL Server. Initial status is provisional under DEC-04 | BKG-02, DEC-04 |
| FR-05/06; RQ-015–021 | Demo attendance, clinical, follow-up and print screens. No clinical persistence/ownership guarantee | OPS-02, CLN-01/02 |
| FR-07; RQ-022/023 | Demo inbox, OTP SMTP unrelated to appointment delivery | MSG-01 |
| FR-09; RQ-024–026 | Demo arithmetic, reports, settings, no persistent ledger/exports | FIN-01, ADM-01 |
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

RQ-013/014 and SCH-02 map to LeaveService, LeaveStore and the doctor/Manager leave screens. LeaveImpactTests and LeaveOperationsTests exercise review freshness, half-open boundaries, protected approval, clock and role guards, competing writes, rollback and withdrawal. SC-22/23 map to ContactService, ContactStore and the receptionist ContactWork screen: unreachable stays open, decline closes, lost slots preserve the cancellation, and only an explicitly agreed booking resolves the task with a replacement. The patient can see both linked references. MSG-01 owns delivery; OPS-02 owns attendance. See PROGRESS for verification outcomes.
