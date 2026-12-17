# Engineering progress
## Trying MediCare · 17 December 2026

The workspace styling release is live at https://caremediclinic.runasp.net/. The hosted directory and specialties were empty during the README review. Use [the local demo](DEMO_CLINIC.md) for the four roles. The new -Start option seeds a separate LocalDB clinic and serves the UI and API together. The seed passed and local checks returned three doctors, four specialties, four successful logins, HTTP 404 for the private manifest and HTTP 401 for anonymous clinical records. No public staff passwords or hosted test records were created.
## Workspace styling review · 17 December 2026

Branch fix/ui-styles-main starts at 350a0fd. Review the responsive registration, staff, reporting, contact, leave, billing and calendar layouts before release. The main release and API are unchanged. Lint, production build and 49 frontend tests passed. Chrome checked 43 workspace routes at 320, 360, 768 and 1360 pixels. Additional English and RTL checks covered the revised header and forms. Reception search, select and change passed with a synthetic patient. No new patient was created. The Vite bundle size warning remains.
## Main deployment verification · 15 December 2026

Keep Essam's merged main at 777aabf as the baseline. The proposed rollback was shelved. Backend tests on that revision passed (62 integration and 46 unit). The release failed on missing Arabic menu labels. Restored translations, removed the duplicate manager directory link and connected existing directory and profile screens to the staff menus. Lint, 49 frontend tests and production build passed. Chrome opened all 43 workspace entries against the matching local API with synthetic accounts and checked assistant replies in all four roles. This verifies navigation only for the other screens. Use the new successful main artifact with docs/MONSTERASP.md. Live deployment remains pending.

## MonsterASP.NET release

Removed review links, route, guide components and review-specific authentication redirects. Switched release automation to build a manual MonsterASP.NET ZIP with separate migration SQL. Frontend lint, 42 tests, build and EF drift check passed. Vite reported a chunk size warning and EF reported a patch-version difference. SQL ran twice in a disposable LocalDB with 15 migrations and zero accounts each time. The packaged Production app passed readiness, anonymous clinical denial, both landing directions and all four role logins using synthetic accounts. Hosted SQL, email and live HTTPS remain unverified.

## Arabic workflow release

Release build succeeded. Release tests passed with 62 integration and 46 unit cases. npm ci, lint, 42 frontend tests and the Vite production build succeeded with a chunk size warning. Chrome checked the English and Arabic landing page, directory, access, review and four signed-in workspaces from 320 to 1440 pixels. Corrected narrow dashboard overflow. The isolated demo reconciled EGP 400 collected and EGP 500 outstanding. Deployment still needs GitHub environment configuration and a hosted smoke test. No production data was seeded.

## Workflow review, 14 December 2026

Main 4f4b387 passed `dotnet build DepiProject.sln -c Release -m:1`, `dotnet test DepiProject.sln -c Release --no-build -m:1` (61 SQL, 35 unit), `npm ci`, `npm run lint`, `npm test` (40) and `npm run build`. The fix branch passed the Release build and all 96 backend cases with expanded print assertions. Its frontend source and lockfile match main. API publish excluded App_Data. Vite reported a large production chunk. NuGet and npm reported no vulnerable packages.

A temporary Chrome harness exercised both main and the branch API with the same built frontend. It covered account registration, access denial, approval, assisted booking, check-in, queue, consultation, amendments, prescription replacement, names on print, download, billing, profile, inbox and assistant. A disposable clinic used America/New_York because UTC had insufficient same-day slots after notice. Each completed browser run verified removal of its own LocalDB database. Live external delivery and Azure deployment were outside the review. Before merging, review the tracked upload in repository history with the owner.

## Gemini demo (16 December 2026)

Configured Gemini 3.1 Flash-Lite for Development only. Live synthetic checks verified the endpoint and compiled provider with local secrets. The sample reply preserved Reschedule and 24 hours. dotnet test DepiProject.sln -c Debug -m:1 --no-restore --filter FullyQualifiedName~NotificationAndAssistantTests passed 5 integration and 19 unit cases. No live browser retest with Gemini. Next rotate the key and check T38. Billing and quota are unverified.

## Assistant and recovery review (16 December 2026)

Expanded local workflow guidance, added role-specific prompts and corrected appointment routing. Verified with dotnet test DepiProject.sln -c Debug -m:1 --no-restore (61 integration, 45 unit), npm run lint, npm test (40), npm run build (chunk warning), and the temporary Chrome browser-to-SQL journey (12 steps, including OTP guidance and rescheduling, disposable database removed). Release output was locked by an existing preview. Live SMTP delivery and external AI were not exercised. Next, verify T36 with a designated test inbox and collect T38 feedback.

## Manual UI review · 14 December 2026

Added a role-filtered test guide, manager directory editing and a prescription void form using the existing API. Frontend lint, all 40 Vitest checks, production build and Release API build passed. Vite warned about bundle size. A Chrome and LocalDB run verified the mobile guide at 390px, filters, saved flags, download, sign-in routing, manager specialty creation and doctor editing, registration, booking, queue, clinical records, amendments, replacement, printing, download, billing, account profile, inbox, assistant and voiding. The automated run removed its database. The complete 41-check walkthrough is for manual review, including alternate outcomes, exports, leave and reminders. Record requested changes by test ID.

**8 December 2026 · development · base 00a6802.** Entry state included two untracked audit/discovery reports and an independent working-copy change to DepiProject.csproj (net10.0/10.0.15). The prior audit's successful API and migration runs apply to the earlier net8.0 source. Seven historical migration IDs are listed in ARCHITECTURE.md.

REC-01 has been accepted. ARC-01 verification below establishes the regression baseline for ARC-02. Operator rotation and the decisions register proceed independently.

## REC-01 verification

Completed in the working tree. AttendanceDialog reuses the existing summary/message styles from CheckInDialog. BookingDialog accepts the recommendation object its shell already passes. Removed unused contact state derivation and documented the narrow lint exception that keeps the horizontally scrollable report table keyboard-accessible.

| Check | Observed outcome |
|---|---|
| npm ci --no-audit --no-fund | Installed 334 packages from existing lockfile. npm flagged the existing ESLint version as deprecated |
| npm run lint; npm test | Lint clean. Five Vitest files, 29 tests passed |
| npm run build and npm run build -- --mode development --outDir <temporary output> | Both succeeded, 2,058 modules transformed in each |
| Vite dev server + isolated headless Chrome | Patient home opened and closed Book a visit. Reception appointments opened and closed Record attendance. Initial automation selected the wrong browser target; rerun on the application tab passed |
| dotnet build DepiProject.sln | Working net10.0 configuration succeeded with zero warnings and zero errors |
| Temporary EF/SQL Server LocalDB harness and host | Discovered all seven migrations, no pending model changes, applied seven to a new uniquely named disposable instance. Public doctors returned HTTP 200. Synthetic manager logged in and accessed the JWT-protected pending list (200). Instance stopped and removed. No shared database used |
| Credential hygiene and Git | Checked working copies of tracked files for the three former secret literals without emitting values; none found. Active private fields empty. Historical commits still contain prior values. Migration files and lockfile have no diff. Existing net10 project-file edit predates REC-01 |

Remaining gates: human-led rotations (DEC-07), instructor decisions (DEC-01/03/04), and verification before a supported release target is adopted (DEC-06). SMTP delivery, full browser-to-database business journeys, clinical ownership and concurrency remain open. The temporary REC-01 smoke run preceded the repository-owned ARC-01 suite below.

During final verification, additional working-tree edits appeared in Program.cs, Model/Specialization.cs, Model/User.cs and the three Services/Email*.cs or IEmailService.cs files. They were outside the recovery edits and were preserved. A final backend rebuild returned zero warnings/errors, and the credential scan passed again. The SQL smoke result applies to the build exercised earlier.

## ARC-01 verification

**8 December 2026 · development.** The REC-01 log already mentions the outstanding edits in Program.cs, Model/Specialization.cs, Model/User.cs and the three email service files. The current diffs change formatting and imports. No separate commit establishes ownership or precise timing. Inspection found no change to authentication logic, configuration bindings, schema or email behavior in those six diffs. The existing project-file change determines the net10.0 target and Microsoft 10.0.15 dependencies. The REC-01 configuration and frontend edits were present at entry. ARC-01 added a solution entry and [xUnit integration project](../tests/MediCare.IntegrationTests/MediCare.IntegrationTests.csproj). The existing public Program entry point supported WebApplicationFactory without a host edit.

On Windows with the .NET 10 SDK and SQL Server LocalDB installed, use an account that can create databases on its own MSSQLLocalDB instance. Run `dotnet test DepiProject.sln` from the repository root. The [fixture](../tests/MediCare.IntegrationTests/ClinicFixture.cs) creates its own GUID-named database using integrated authentication on that fixed local instance. It checks the effective application connection, migrates before bootstrap, uses synthetic users and manager settings, generates separate JWT and OTP keys, and replaces email delivery with a throwing test service. Cleanup disposes the host and drops only the exact database successfully created by the fixture.

| Verification | Observed result |
|---|---|
| Solution restore and build | Real host and tests compiled for net10.0 with Microsoft.AspNetCore.Mvc.Testing 10.0.15 and the existing EF Core SQL Server packages. Build had zero warnings and errors. |
| Project test run and solution repeat | All 8 tests passed twice. The repeat used an unusable inherited DefaultConnection. A separate query of LocalDB master after teardown found zero ARC-01 databases. |
| Migration parity | Discovered and applied the exact seven historical IDs on a new database. A second migration pass retained the IDs and seeded manager row. No unapplied migration or pending EF model change. |
| Frontend | Lint passed, all 29 tests in five files passed, and the production build succeeded. |

See [traceability](TRACEABILITY.md#arc-01-regression-evidence) for scenario coverage. No new defect surfaced in the exercised contracts. The previous audit's public vacation reason privacy finding (CURRENT_STATE_AUDIT.md §12) and DEC-07 credential rotation remain open. ARC-02 can begin with these tests as its baseline. Assembly discovery and preservation on a migrated clone must be verified again during extraction.

## ARC-02 verification

**8 December 2026 · development.** ARC-01 was accepted at entry. The tree included uncommitted REC-01 and ARC-01 work and team edits to the host, email services and two entities. The 26 files moved from DepiProject to MediCare.Data have matching pre/post working-copy SHA-256 hashes, including the edited User and Specialization files, seven migrations, seven designers and the snapshot. The solution and host project reference the new Data library. Controllers, bootstrap, JWT, the connection-string key, tests and frontend source required no edits.

| Check | Observed result |
|---|---|
| Pre-extraction database | Created an exclusive GUID-named LocalDB catalog, ran EF 10.0.15 database update against the original host, and inserted a synthetic Identity user, linked patient and specialization. Captured SQL metadata, table object IDs/creation dates, complete history rows and full-row SHA-256 digests before moving files. |
| Post-extraction CLI | Used a temporary dotnet-ef 10.0.15 executable with target MediCare.Data, startup DepiProject and context DepiDbContext. Migrations list discovered the seven historical IDs in ARCHITECTURE.md. The pending-model check passed. Database update reported zero migrations applied on the populated catalog. |
| Existing database parity | All 15 table object IDs and creation dates matched. The seven history IDs and product versions, column definitions, defaults, index/key definitions, foreign keys and referential actions matched. All three synthetic record digests matched, including the patient's user reference. |
| Fresh database parity | Created a second exclusive empty LocalDB catalog. EF applied all seven migrations from MediCare.Data. Its SQL schema and complete migration history matched the pre-extraction baseline byte for byte in the ordered comparison. Schema capture SHA-256: 80D74AB357821C0B77B2044293238949F2AA4F49718FE9FDEF7A99CC0C71E67D. Both named verification catalogs were removed, with zero remaining. |
| Backend | Initial build succeeded with a transient MSBuild cache file contention warning. Final dotnet build DepiProject.sln --no-restore -m:1 succeeded with zero warnings and errors. dotnet test DepiProject.sln --no-build passed all eight original SQL-backed regression tests. |
| Frontend | npm run lint passed. npm test passed all 29 tests across five files. npm run build produced the production bundle. |

ARC-03 can begin with this baseline. Direct controller access to the context remains in scope for later slices. The LocalDB suite requires Windows. Production hosting and credential rotation remain separate release concerns.

## ARC-03 verification

**8 December 2026 · development.** Added the Services and unit-test projects and extracted all six public GET actions in DoctorsController. The two manager writes and the separate availability controller retain their earlier implementation. Existing team changes and the original eight regression tests were preserved.

| Check | Observed result |
|---|---|
| dotnet build DepiProject.sln | All five net10.0 projects built with zero warnings and errors. |
| dotnet test DepiProject.sln --no-build | 12/12 SQL-backed integration cases passed (8 existing and 4 new), plus 5/5 isolated interval validation cases. |
| Directory contracts and SQL translation | Anonymous requests through the real host exercised all six reads. Verified the seven-field JSON projection including nulls, approval and three activity flags, trimmed substring matches, specialization, empty lists, missing query input and hidden-doctor 404s. SQL Server evaluated coverage, vacation dates and appointment overlap including touching boundaries, completed and cancelled statuses. |
| Transaction and DI | A scoped repository read a flushed doctor inside the transaction. After commit a separate context found the doctor, Identity user and specialization. After a forced exception following a flush, none of the three existed and the scoped change tracker was empty. |
| EF and migration integrity | dotnet-ef 10.0.15 migrations list --no-connect (Data target, Web startup) listed all seven original IDs. The pending-model check reported no changes. All 15 migration/designer/snapshot Git blobs matched their historical contents. The SQL-backed suite independently verified actual application and reapplication behavior. |
| Frontend | npm run lint passed, npm test passed 29/29 tests, and npm run build produced the production bundle. |

SEC-01 and UI-01 can start independently under their existing plan dependencies. Operator access is still required for credential rotation, and academic acceptance of the React presentation remains open. Public contact fields, free-text vacation reasons and inconsistent visibility/blocking rules across scheduling endpoints remain separate review items. See CURRENT_STATE_AUDIT.md and SCH-01.

## SEC-01 verification

**8 December 2026 · development.** Inspection confirmed request-ID-only reset authorization, inconsistent recovery acknowledgements, fresh-request bypass of the resend delay, unchecked JWT account and role state, email-based startup promotion, and public contact and leave-reason disclosure. The changes are confined to the existing authentication, account lifecycle and public response boundaries. See [UI-01 contracts](ARCHITECTURE.md#contracts-for-ui-01).

| Check | Observed result |
|---|---|
| Backend build and repeatability | dotnet build DepiProject.sln succeeded with zero warnings and errors. On the final tree, dotnet test DepiProject.sln --no-build -m:1 passed twice with 21/21 SQL-backed integration cases and 5/5 unit cases each time. Earlier runs under workstation memory pressure timed out during LocalDB creation/login. SQL fixture classes now run sequentially; simultaneous reset requests within a test remain concurrent. After the final repeat, LocalDB contained zero fixture databases. |
| Recovery and authentication | Nine new SQL-backed cases cover lockout expiry, deactivation and role removal, bootstrap collision, delivery quota, invalid/exhausted/expired OTPs, independent expiring proofs, cross-account rejection, concurrent reset, replay, session revocation and the shared HTTP rate limiter. The fixture captures codes in memory. No SMTP delivery was attempted. |
| Public reads | The existing directory regression expects the deliberately reduced public profile and still checks exact JSON equality. The vacation regression stores a private reason and verifies that both its field and content are absent in the public GET. |
| Schema | No migration added. The seven historical migrations, seven designers and snapshot matched their historical Git blobs. The SQL-backed suite checks all seven IDs, application/reapplication and pending-model changes. |
| Frontend | npm run lint passed; npm test passed 29/29 in five files; npm run build succeeded. |
| Credential hygiene | Active tracked appsettings files had no populated signing key, OTP key, SMTP password or bootstrap password. No SQL password or access-token connection option or credential override in launch profiles was found. Historical credentials were not inspected. |

Human rotation of previously exposed JWT, OTP and SMTP credentials is outstanding. UI-01 may use the verified contracts with synthetic identities in isolated development. Live deployment still requires rotation evidence, appropriate rate-limit/proxy configuration, shared protected Identity keys where applicable, and a delivery check with an authorized mailbox.

## UI-01 verification

**9 December 2026 · development.** Replaced the mounted demo role selector and fixture-backed workspace with memory-only authentication and authorized routes. Reused the existing access panel, landing design, workspace shell, navigation, form, directory card and staff administration components. Real API calls cover patient and doctor enrollment, sign-in, recovery, Manager decisions, public doctor discovery and date-specific availability. See [API configuration and startup](ARCHITECTURE.md#running-the-integrated-frontend-locally).

| Verification | Actual result |
|---|---|
| Backend | Solution build had zero warnings and errors. 21/21 LocalDB integration cases and 5/5 unit cases passed. All 15 migration, designer and snapshot files matched historical Git blobs. |
| Frontend | Lint and Vite production build passed. Vitest passed 37/37 in seven files, including all 29 earlier tests. Eight added cases cover validation and HTTP errors, rejected or expired sessions, authorized routes, registration confirmation, recovery stages, filter intersection, loading, empty and error presentation. |
| Browser to SQL | Headless Chrome used React → Vite proxy → Kestrel → a fresh seven-migration LocalDB catalog. Patient registration and login opened the patient workspace. Direct Manager navigation was denied. A pending doctor failed login; Manager approval through React enabled doctor sign-in and directory visibility. Independent SQL joins confirmed the linked patient profile and Patient role, the doctor review and Doctor role. A second application was rejected through React and its reason verified in SQL. |
| Directory and availability | Combined partial name, partial city and specialization search found the approved doctor. An unmatched city showed an empty state. A synthetic persisted 09:00–10:00 working interval yielded 09:00–09:30 and 09:30–10:00 for the selected date. A separate browser-injected 503 exercised loading, error and retry; retry returned real data. |
| Recovery and lifecycle | A loopback SMTP capture received the synthetic OTP. React used the original handle for resend, verified the OTP, submitted the in-memory proof, and logged in with the new password. Logout blocked a protected link. Refresh returned to sign-in. Deactivating the synthetic Manager in SQL caused the next protected queue request to end the browser session. |
| Isolation | Two temporary browser runs used synthetic accounts and separately owned catalogs. API, development server and sink used loopback ports. Cleanup reported zero remaining owned catalogs in each run. Browser automation used temporary tooling outside the repository. No shared database or external mail recipient was used. |

SCH-01 may begin. The read-only directory uses separate server endpoints for combined filters, and the two scheduling queries still differ on eligibility and blocking statuses. Booking, clinical care, reception operations, payments and notifications remain disconnected. Production rotation and deployment checks from SEC-01 remain open.

## SCH-01 verification

**9 December 2026 · development.** Both date-specific availability and directory range filtering now use the same doctor eligibility, published offering and slot calculation. Manager schedule changes use the existing Unit of Work and a doctor-row lock. Doctors have a read-only own-schedule screen. Patient selection highlights a slot locally.

| Verification | Observed result |
|---|---|
| Migration | EF Core 10.0.15 generated 20261209044504_SchedulingTerms and the snapshot. Fresh LocalDB fixtures applied eight migrations. A separate database stopped at the seventh migration was populated with a legacy doctor, patient and appointment, then upgraded. The original history rows and a SHA-256 fingerprint of the legacy appointment and linked identities matched. Its UTC fields remained null and no doctor offerings were backfilled. |
| Schema | Verified four new check constraints, foreign keys for doctor breaks and offerings, the original doctor index, the new doctor/UTC interval index and the weekly break index. EF reported no pending model changes. All fourteen original migration/designer files matched Git baseline 00a6802. |
| Backend build and tests | Final solution build completed with zero warnings/errors. All 21 SQL Server integration cases and all 9 backend unit cases passed. One browser rerun timed out on the Manager screen; after shutting down idle build servers and extending the browser wait, the full final journey passed on a fresh catalog. |
| Backend assertions | Updated the seven-only migration assertion for the eighth ID. The former two-slot assertion now expects seven grid starts for a 30-minute offering in one hour. Range search checks exact saved duration, half-open adjacency and release by Completed/Cancelled status. Added Cairo DST gap/fold, exact notice/horizon, elapsed time, break fit, unpublished terms, invalid type/duration, ownership, authorization and protected-write checks. |
| Browser to SQL | Real React → Vite → Kestrel → disposable LocalDB. A Manager saved a 30-minute consultation at 310.50 EGP, a 15-minute follow-up at 90.75 EGP, 09:00–11:00 hours, a 09:30–10:00 break and a whole-date vacation. Doctor saw the saved schedule. Patient saw both terms, a consultation ending at 09:30 and a follow-up starting at 09:15. Cross-break slots were absent and the vacation date returned no times. After selecting a slot SQL still contained zero appointments. Browser and upgrade catalogs were removed. |
| Frontend | npm run lint and production build succeeded. npm test passed 37/37. |

BKG-01 can begin engineering against the shared scheduling service. Release of a booking writer requires the DEC-04 disposition, protected patient and doctor capacity checks, deterministic lock order, atomic snapshots, idempotency, follow-up eligibility and real SQL competing-request tests. OPS-01 owns targeted schedule-impact handling. FullCalendar belongs to the appointment dashboard. See [scheduling and transaction contracts](ARCHITECTURE.md#sch-01-scheduling-contract).

## BKG-01 verification — 9 December 2026

Implemented on development over 7c3a062 with the existing SCH-01 and team edits present. The patient directory now submits real bookings. Migration 20261209125521_AtomicBooking adds booking snapshots, recipient-addressable versioned events and a patient interval index. The eight preceding migrations and their eight designers match HEAD.

| Check | Observed outcome |
|---|---|
| dotnet build DepiProject.sln --no-restore -m:1 | .NET 10 solution built with zero warnings and zero errors |
| dotnet test DepiProject.sln --no-build -m:1 | 29/29 SQL integration cases and 12/12 unit cases passed. An earlier assertion expected 403 for a deactivated profile. The SEC-01 session validator rejects that token with 401 before the controller. The corrected test also verifies no appointment was written. |
| Independent HTTP requests against LocalDB | Same key and normalized payload returned one reference and one event. Different patients competing five minutes apart for the same doctor produced one booking. One patient competing across two doctors produced one booking. Exact adjacency succeeded. An offering change racing a booking produced one winner and matching persisted terms. |
| Contention and failure | Holding the doctor's transaction lock produced 503. Retrying after release succeeded. A test-only SQL check forced the event insert to fail after appointment creation. An independent context found zero appointments/events for that doctor and retrying the same key succeeded. |
| Migrations | Fresh fixture databases applied all nine migrations. A disposable eight-migration database contained synthetic history with both unresolved local times and previously populated UTC. The upgrade preserved a fingerprint of the records and original eight history rows, left old appointments without booking records, and verified unique reference and actor/key indexes, three booking foreign keys, trusted terms constraint and no pending EF model changes. |
| Headless Chrome, Vite, Kestrel and LocalDB | A synthetic patient found an approved doctor and chose a 30-minute consultation. A concurrent fee change from EGP 310.50 to 311.25 forced review and fresh consent. After commit the browser deliberately lost the response. Retrying the identical body recovered reference 6aa5734c-239f-47dd-b6a6-b5a42606e304. SQL verified one Confirmed appointment, ownership, UTC duration, EGP 311.25, and matching event version. Another patient received 409 and the committed slot disappeared from availability. Browser and upgrade databases were removed. |
| npm run lint, npm test, npm run build | Lint and production build passed, with 37/37 frontend tests passing. |

BKG-02 engineering can build on this baseline under provisional DEC-04. Its mutation paths must enforce ownership, expected version, saved cutoff, ordered capacity locks, atomic history/events and original-receipt replay. Academic acceptance of immediate confirmation still requires a reviewer decision on doctor approval/rejection. The plan's positive real follow-up scenario requires persisted clinical recommendations from CLN-01. BKG-01 rejects unsupported follow-ups. MSG-01 owns event dispatch.

## BKG-02 budget stop — 9 December 2026

Stopped implementation at the 49% usage reading. The owner accepted and personally tested BKG-01, and postponed the detailed source walkthrough. Baseline HEAD is 7c3a062 on development. The local Git tree ref refs/checkpoints/bkg01-01f3fccb77 preserves the accepted working tree, including untracked booking files. All BKG-02 work is uncommitted. No automated run targeted MediCare_ManualDev. The owner's running API was left alone.

Backend checkpoint: protected filtered appointment lists, owner detail/change history, replacement-slot lookup, transactional cancellation/rescheduling, saved deadline, operation replay, before/after history, versioned events and immutable booking-creation replay. See ARCHITECTURE for routes and scope. New core files are AppointmentsController.cs, AppointmentManagement.cs, AppointmentStore.cs, migration 20261209153825_AppointmentManagement and its designer, AppointmentManagementTests.cs and AppointmentDeadlineTests.cs. Existing booking, scheduling, EF model/snapshot, DI, migration assertion and milestone documents were updated. FullCalendar, its React/time-grid/Luxon adapters and Luxon were added to package.json and package-lock.json. UI integration has not begun.

Verification: dotnet build DepiProject.sln -c Release --no-restore -m:1 passed with zero warnings/errors. dotnet test DepiProject.sln -c Release --no-build -m:1 passed 34/34 SQL integration and 16/16 unit tests. Tested duplicate move, cancellation replay, creation replay after later changes, ownership, stale versions, re-consent, self-overlap, patient overlap, concurrent move/cancel, competing moves, new booking versus move, event failure rollback, inclusive cutoff and capacity release. Fresh installation applied ten migrations. An independent populated 9-to-10 LocalDB upgrade preserved both timestamp forms, the booking row, reference, key and migration history. EF reported no model drift. All nine historical migration/designer pairs matched the checkpoint text. The upgrade catalog was removed and the fixture runs completed. Frontend tests/lint/build and BKG-02 browser-to-SQL verification remain pending.

Continuation requires explicit owner authorization. Keep the accepted tree and use Release while the owner's Debug host is active. First complete SQL read-contract tests for assigned doctor versus another doctor, Receptionist/Manager, date-range/pagination, legacy null terms and the cutoff via HTTP. Review any gaps in protected detail/view contracts. Wire Shell.jsx appointment pages to the new read APIs, add owner details/history, cancellation and replacement review/consent, stale/ambiguous-response recovery, refresh and accessible states. Connect Doctor FullCalendar day/week in clinic time with a list alternative and preserve existing schedule settings. Add frontend tests, then run lint, Vitest, production build and a synthetic disposable browser-to-SQL journey for all thirteen acceptance steps. Recheck actual usage at each natural checkpoint. BKG-02 remains open and OPS-01 has not started.

### BKG-02 resumed verification

Owner authorized continuation in the next usage window. Release build passed with zero warnings/errors. All 37 SQL integration tests, 16 backend unit tests and 40 frontend tests passed (93 total). Frontend lint and production build passed. New tests exercise doctor assignment, reception access, date range, pagination, unknown legacy terms, HTTP cancellation at the saved cutoff and one tick inside it, UTC calendar ranges, legacy list handling and change request contracts. The React appointment workspace, patient change dialog and lazy-loaded Doctor calendar are wired to the mounted application. FullCalendar is read-only. Nine-to-ten upgrade and clean-install evidence is in the preceding checkpoint. Browser acceptance is recorded separately below.

Final Chrome → production React build → Kestrel → disposable LocalDB journey passed all thirteen BKG-02 acceptance steps. Reference c5957078-e84c-40df-943a-0fd61600568f moved from 09:00 to 10:00 at version 2. A competing booking took the original slot and an attempted move back failed, preserving 10:00/version 2. The doctor saw the assigned appointment in day/week views. The patient cancelled at version 3, saw retained history, and SQL showed two history rows. Availability released 10:00. Another patient received 404 for the reference and history. Earlier browser attempts timed out during initial navigation, sign-in navigation and history filter selection. The final driver used the production build, awaited authentication and selected the history option reliably. All browser test catalogs were removed. MediCare_ManualDev was untouched.

BKG-02 acceptance complete in the uncommitted development working tree. OPS-01 can begin under separate authorization. DEC-04 academic review and MSG-01 delivery remain open.

## OPS-01 partial checkpoint — 10 December 2026

The accepted BKG-02 working tree is recoverable at refs/checkpoints/bkg02-8ab7834757, built from the BKG-01 tree plus an explicit list of BKG-02 paths using a separate index. HEAD remains 7c3a062 on development. Both checkpoint refs are local trees. Preserve untracked files. The owner accepted BKG-02 and deferred the detailed walkthrough until release. AGENTS.md records the 90% execution ceiling.

Implemented doctor leave creation, own list and decision history; manager list, read-only impact preview, acknowledged approval, rejection and approved withdrawal; and own pending withdrawal. A protected doctor-first transaction rereads the version, active Manager and impact snapshot. A stale snapshot or overlap requiring manual coordination rejects approval. Eligible future reservations are clinic-cancelled using BKG-02 history and version events. Affected patient locks are acquired in ordinal account order. Leave contact tasks are created in the same commit. Withdrawal preserves cancellations and tasks. Approved UTC blocks flow through authoritative slot calculation, while historical whole-day vacations retain existing semantics. Private leave reasons stay on restricted leave routes. The patient history component distinguishes clinic cancellation.

New files include LeaveController.cs, LeaveService.cs, LeaveStore.cs, LeaveModel.cs, LeaveImpactTests.cs and migration 20261209221833_DoctorLeaveImpact with its designer. Registration, context/model snapshot, scheduling query, migration assertion and patient history display were updated. Release solution build passed, and three focused SQL tests passed: migration discovery/application, no model drift and the leave lifecycle from stale preview through approval, adjacency, two cancellations/tasks, withdrawal and rebooking. Only disposable test databases were used. No transactions or migrations remain in flight.

Continuation requires authorization. First implement receptionist task list/detail, auditable attempts, versions and persistent replay using the new LeaveContacts/ContactAttempts tables. Extract a transaction-participating creation boundary from BookingService for explicitly agreed linked replacements. Verify lost slots, concurrent resolution, rollback and notification semantics. Wire doctor, manager and reception React workflows and patient replacement links. Finish concurrency, privacy, validation and negative tests, ten-to-eleven populated upgrade, full regression, and all fifteen browser-to-SQL steps. Update ARCHITECTURE, BUSINESS_RULES, DECISIONS, IMPLEMENTATION_PLAN, TRACEABILITY and this ledger with actual evidence. OPS-01 is open; OPS-02 is not ready.

## OPS-01 verification — 10 December 2026

Completed handover verification from Codex commit `627f425` on `development`. The rate-limiter fixture fix (`IClassFixture<ClinicFixture>` on `LeaveTests`) was already present in `627f425`. Added focused assertions in `tests/MediCare.IntegrationTests/LeaveOperationsTests.cs` covering private leave reason exclusion on public/patient/contact endpoints, `ClinicCancelled` appointment history, patient `/api/contact-tasks/related/{reference}` ownership, ordered contact attempt history, pending-leave availability, and role/state/no-self-approval transition boundaries.

| Check | Observed result |
|---|---|
| Backend Release build | `dotnet build DepiProject.sln -c Release --no-restore -m:1` passed with 0 warnings and 0 errors |
| Backend SQL integration & unit tests | `dotnet test DepiProject.sln -c Release --no-build -m:1` passed 45/45 SQL integration tests and 16/16 unit tests (0 failed, 0 skipped) |
| Frontend lint, tests & production build | `npm run lint` clean; `npm test` passed 40/40 tests across 8 Vitest files; `npm run build` transformed 1,994 modules cleanly |
| Total automated tests | 101 passing tests (45 SQL integration + 16 backend unit + 40 frontend) |
| EF Core & 10→11 upgrade | `dotnet-ef` 10.0.15 reported 11 migrations (latest `20261209221833_DoctorLeaveImpact`) and zero pending model changes. Fresh install verified `CK_DoctorLeaves_Interval`, foreign keys and indexes (`IX_ContactAttempts_AppointmentId_OperationKey`, `IX_DoctorLeaves_DoctorId_State_StartUtc_EndUtc`, `IX_LeaveContacts_LeaveId`, filtered unique `IX_LeaveContacts_ReplacementId`). Populated 10-to-11 upgrade preserved booking references, terms, `AppointmentChanges`, `BookingEvents`, idempotency keys/fingerprints, modern UTC and legacy null-UTC timestamps, and `DoctorVacations` rows byte-for-byte |
| Browser-to-SQL (15 steps) | Headless Chrome → production `dist/` bundle → Release Kestrel host → disposable LocalDB catalog passed all 15 OPS-01 acceptance steps: approved doctor & working hours; 3 bookings (2 overlapping + 1 adjacent); pending leave preserving bookings; Manager impact preview & explicit approval; SQL confirmation (`DoctorLeaves` v2 `Approved`, 2 `ClinicCancelled` bookings/changes/events/tasks, adjacent booking preserved); public availability exclusion & private reason omission; Receptionist queue, `Unreachable` attempt, explicit patient agreement & linked replacement booking; SQL confirmation (`Resolved` task, `ReplacementBooked` event, 2 `ContactAttempts`); patient cancelled/replacement view & linked references; Patient/Receptionist denial on Manager routes; and Manager withdrawal preserving cancelled bookings while reopening `09:00` slots |
| Database isolation | All disposable `MediCare_EF_*`, `MediCare_OPS01_Browser_*` and `MediCare_ARC01_*` catalogs were dropped after verification; `MediCare_ManualDev` remained untouched |

OPS-01 acceptance criteria are satisfied. OPS-02 has not started and is ready for separate project-owner authorization. Accepted checkpoints preserved: `refs/checkpoints/bkg01-01f3fccb77`, `refs/checkpoints/bkg02-8ab7834757`. See [handover](HANDOVER.md) for exact continuation commands.

## OPS-02 MVP · 10 December 2026

Started on development at 627f425 with the accepted OPS-01 checkpoint and the team's uncommitted handover, tests, documentation and migration formatting preserved. Migration eleven matches the OPS-01 checkpoint. Clinic-only registration, staff booking, check-in, queue, consultation and attendance workflows now use real SQL persistence. The first focused run identified ASP.NET record validation attributes targeting properties and the test host propagating a forced SQL exception. Corrected the binding and verified rollback at the host boundary. Independent SQL tests passed for check-in racing both cancellation and leave approval, doctor active-consultation exclusion, terminal attendance outcomes, actor attribution and duplicate registration.

The final headless Chrome → Vite production bundle → Release Kestrel → LocalDB run passed all 12 OPS-02 acceptance steps. The linked synthetic patient's completed appointment was 04ef923a-ba8e-4d58-96b4-0aad48b14918. Starting a concurrent consultation for c8fda258-d085-45b2-8c0f-9cbfa089ba34 was rejected. SQL verified staff attribution, patient, terms, arrival, start, completion and versioned history. The patient's browser showed the completed history, and its lookup API request was forbidden. The harness dropped its disposable database and confirmed zero remaining copies. No operations targeted MediCare_ManualDev.

## OPS-02 separation-of-concerns cleanup · 10 December 2026

Kept the verified OPS-02 routes, role checks, response properties, booking behavior and attendance transitions while separating clinic patient operations, day reads and attendance writes into focused application services. Split patient and visit persistence contracts/adapters, moved action-string mapping to the HTTP boundary with a typed `AttendanceAction`, and separated the reception registration/booking and clinic-day React screens. No schema or migration changes.

Verification before refactoring passed 50 SQL integration tests, 16 backend unit tests and 40 frontend tests, plus frontend lint and production build. Final post-refactor backend results are recorded below after the Release suite completes; frontend tests/lint/build passed after the component split.

Final post-refactor `dotnet test DepiProject.sln -c Release --no-restore -m:1` passed 50/50 SQL integration tests and 16/16 unit tests. One preceding full run had two LocalDB connection/command timeouts; both tests passed in isolation and the full suite then passed. Frontend verification passed: 40/40 Vitest tests, ESLint, and the Vite production build. No migration or schema change was introduced.

No reliable five-hour usage meter was exposed in this environment; no consumption or remaining-time estimate is recorded.

Final verification passed. `dotnet build DepiProject.sln -c Release --no-restore -m:1` reported zero warnings/errors. `dotnet test DepiProject.sln -c Release --no-build -m:1` passed 50 LocalDB integration and 16 unit tests; `npm test` passed 40 frontend tests (106 total). `npm run lint` and `npm run build` passed. All five new SQL tests passed, including concurrent use of one staff booking key for different patients/doctors.

All eleven migration files match the accepted OPS-01 checkpoint. Fresh installation and runtime model parity passed. On populated migration eleven, EF update was a no-op. SQL signatures of all account, patient, doctor, appointment, booking, event, change, leave, decision, contact, attempt and migration-history rows matched before and after, including a resolved replacement pair. Operational timestamps come only from actual events.

OPS-02 MVP is verified. The local Git tree ref is `refs/checkpoints/ops02-mvp`. Phase 2 (CLN-01/CLN-02) awaits explicit owner authorization.

## 11 December 2026 · CLN-01 / CLN-02 selective integration

Development HEAD bf5dc0072562ba1f78b0d7946ad82f9ec0eccd81. Pre-integration tree refs/checkpoints/pre-cln-mvp = fb3a596ac318a6404a9ebdf4c7ec88d745be3552 includes all seven pre-existing unstaged files. OPS-02 tree d51592b17b6fe95865021fd915c586f27f4d0ede is preserved. The local development index remains separate from the checkpoint index.

Provenance: origin/medical-records-prescriptions at f2f2cf1aedd0acc13c5717f8f4c1ca9b200dc21f. Selectively reused Ahmed-Hegazy101’s ClinicalEntities, ClinicalContracts, ClinicalService, ClinicalModel, ClinicalStore, LocalClinicalFileStore and ClinicalController from 6d96f86. Adapted DI and the existing DbContext. Excluded the incoming desk routes, application settings, dependency changes and image. Clinical booking integration was applied to the already-edited BookingService.

The clinician opens an assigned encounter by reference at GET /api/clinical/visits/{reference}. Record, prescription and document writes under /api/clinical/appointments/{appointmentId} independently enforce actor ownership. Record transitions require expectedVersion. Prescription transitions and edits require versionId and expectedRevision (zero for the first draft). Patient endpoints under /api/clinical/patients/me, version print reads and document downloads enforce account ownership and release. Medical history, allergy status, treatment plan, internal notes, duration and follow-up deadlines are persisted. Internal notes are omitted from patient-visible content. The original OPS desk action URLs are intact.

The deployment history of migration 20261210233101 could not be verified across supported installations. Retained its migration and designer unchanged, then generated the forward correction with dotnet-ef 10.0.15. A unique LocalDB populated at migration eleven retained its clinic-only patient on upgrade to thirteen. The runtime model drift check passed. No shared database was used.

Browser verification used headless Chrome, the production Vite bundle, Release Kestrel and a uniquely named LocalDB. The full reception → assigned doctor → linked patient journey passed. Browser and SQL assertions covered multi-item persistence, private draft denial, release, unchanged current prescription while preparing a replacement, proper supersession, persisted author/patient print data, PDF rendering, actual print action, byte-identical authenticated download, and staff denial. All twelve OPS-02 browser acceptance steps passed. Completed synthetic visit 381015e4-b35e-4f9f-add1-7ad529e92009. The disposable browser database was removed. The host-local harness and receipt are under %TEMP%/med-cln-mvp-run and %TEMP%/clinical-browser2.log.

Storage recovery drill passed on a separate disposable SQL inventory: the offline utility reported a missing referenced file, quarantined an orphan and preserved the referenced file. Production malware scanning, retention and backup operations require deployment decisions. The academic file reader supports classic cross-reference PDFs, PNG and JPEG. No external services or live clinical data were used.

The clinical fixture is isolated from the historical desk fixture. Release build completed with zero warnings and errors. The full suite passed 52 SQL integration cases, 16 backend unit tests and 40 frontend tests (108 total including the 106 historical cases). Frontend lint passed and Vite built 2,001 modules. A final working-tree audit found synthetic test uploads under App_Data. Their bytes matched the test fixture and they were relocated outside the repository. Private runtime uploads are now excluded from Git. The host resolves the configured storage path when the scoped adapter is requested. The final Release rebuild passed and the full backend suite was rerun to verify this adjustment.

The five-hour provider window began this task at 19% consumed. At the 85% handover threshold, verification was running against disposable databases; no further feature work was scheduled.

**Swagger route-conflict fix & final CLN-01 / CLN-02 verification · 11 December 2026.** Owner manual testing in Development on port 5001 surfaced `SwaggerGeneratorException` because `DeskController.Attendance` (`check-in|no-show|arrived-not-seen`) and `DeskController.Consult` (`start|complete`) both produced the constraint-stripped OpenAPI template `POST api/desk/visits/{reference}/{actionName}`. Replaced those two regex-constrained actions in `DepiProject/Controllers/DeskController.cs` with five explicit route actions (`check-in`, `no-show`, `arrived-not-seen` under `Receptionist`; `start`, `complete` under `Doctor`) delegating to a shared `Transition` helper, preserving all public URLs, authorization, validation, concurrency protection and appointment versioning without `ConflictingActionsResolver`. Added `SwaggerGeneratesDocumentAndUiWithAllDeskRoutes` in `tests/MediCare.IntegrationTests/DeskOperationsTests.cs` (with `OpenDevelopmentHost()` in `ClinicFixture.cs`).

After the final code edit: `dotnet build DepiProject.sln -c Release --no-restore -m:1` passed with 0 warnings and 0 errors; focused `DeskOperationsTests` passed 6/6; full `dotnet test DepiProject.sln -c Release --no-build -m:1` passed 53/53 SQL integration tests and 16/16 unit tests (0 failed, 0 skipped); and a live Development Kestrel host against a disposable LocalDB catalog returned HTTP 200 for `/swagger/v1/swagger.json` (all 8 `/api/desk/*` operations present) and `/swagger/index.html`. All disposable test catalogs were dropped and `MediCare_ManualDev` remained untouched. Local verified tree ref `refs/checkpoints/cln-mvp` includes this fix (all prior checkpoints and the live index preserved; no push or merge performed). Owner authorization is required before beginning FIN-01 or ADM-01.

## FIN-01 + ADM-01 MVP verification — 11 December 2026

Implemented Phase 3 (`FIN-01 + ADM-01` academic MVP) on `development` (`bf5dc00` + `refs/checkpoints/cln-mvp` `d21794d1ff324d5eae67d2d6a23631c002c64e65`):
- **FIN-01:** Added migration 14 (`20261211103634_FinanceBillingPayments`) creating `PaymentTransactions` (`CK_PaymentTransactions_Valid`, unique `(ActorId, IdempotencyKey)`, FK to `BookingRecords`). Implemented `FinanceController`, `FinanceService`, `FinanceStore`, `CollectionsWorkspace.jsx`, and `PatientBilling.jsx`. Only `Completed` appointments with saved `BookingRecord` terms are billable at their booking-time `Fee` (`EGP`); concurrent payments serialize under `sp_getapplock` (`finance/appointment/{appointmentId}`).
- **ADM-01:** Extended `ManagerController` with `GET /api/Manager/users`, `PUT /api/Manager/users/{userId}/status` (last-Manager and self-deactivation guards + security-stamp revocation), `GET /api/Manager/dashboard`, and JSON/PDF/XLSX reports (`AdminReportService`, `AdminAnalyticsStore`, `ReportExporter`). Upgraded `ManagerStaffAdmin.jsx` (`UI-FIX-01` Receptionist creation + user management), `ManagerOverview.jsx` (9 real SQL KPIs + 3 `chart.js` charts via `ChartCanvas.jsx`), and `ManagerReports.jsx`.

| Check | Observed result |
|---|---|
| Backend Release build | `dotnet build DepiProject.sln -c Release --no-restore -m:1` passed with 0 warnings and 0 errors |
| Backend SQL integration & unit tests | `dotnet test DepiProject.sln -c Release --no-build -m:1` passed **55/55** SQL integration tests (`MediCare.IntegrationTests.dll`) and **27/27** unit tests (`MediCare.UnitTests.dll`), 0 failed, 0 skipped |
| Frontend lint, tests & production build | `npm run lint` clean; `npm test` passed **40/40** tests across 8 Vitest files; `npm run build` transformed 2,012 modules into `dist/` |
| Total automated tests | **122 passing tests** (55 SQL integration + 27 backend unit + 40 frontend) |
| EF Core & 13→14 upgrade | `dotnet-ef` 10.0.15 reported 14 migrations (latest `20261211103634_FinanceBillingPayments`) and zero pending model changes. Fresh install verified `CK_PaymentTransactions_Valid`, foreign key, and indexes. Populated 13→14 upgrade preserved `BookingRecords`, `Appointments`, `MedicalRecords`, `ClinicalDocuments`, and timestamps (`PARITY_13_TO_14_OK`) |
| Browser-to-SQL (16 steps) | Headless Chrome → production `dist/` → Release Kestrel → disposable LocalDB passed all 16 FIN-01 + ADM-01 acceptance steps: Manager sign-in; UI Receptionist creation (`UI-FIX-01`); Receptionist sign-in; completed 310.50 EGP consultation; partial 100.00 EGP Cash payment & SQL actor/balance verification; remaining 210.50 EGP Card payment → `Paid`; excessive payment rejection (`409`); Patient billing view; Manager dashboard (`310.50 EGP`) & 3 Chart.js canvases; PDF & Excel report downloads; and UI/API denial (`403`) for unauthorized roles |
| Swagger & DB safety | `SwaggerGeneratesDocumentAndUiWithAllDeskRoutes` passed and live Development Kestrel returned HTTP 200 on `/swagger/v1/swagger.json` and `/swagger/index.html`. All disposable databases dropped; `MediCare_ManualDev` untouched |

Verified tree checkpoint: `refs/checkpoints/fin-adm-mvp`. Deferred: online payment gateways, manual payment refunds/reversals, taxation/insurance/payroll ledgers, and `MSG-01` / `AI-01` (awaiting separate owner authorization).

## MSG-01 + AI-01 MVP verification — 11 December 2026

Implemented final functional phase (`MSG-01 + AI-01` academic MVP) on `development` (`bf5dc00` + `refs/checkpoints/fin-adm-mvp`):
- **MSG-01:** Added migration 15 (`20261211113824_NotificationsAndDelivery`) creating `EventDispatches` (`CK_EventDispatches_Status`, PK `SourceKey`) and `Notifications` (`CK_Notifications_Delivery`, unique `(RecipientUserId, SourceKey)`, read/index keys). Implemented `NotificationFactory`, `NotificationProcessor` (`MaxAttempts = 3` bounded retry), `NotificationBackgroundService` (`PeriodicTimer`, `Notifications:PollSeconds`), `NotificationStore`, `NotificationsController`, `NotificationHub` (`/api/hubs/notifications` with query/Bearer JWT auth and `Clients.User(userId)` isolation), `SendGridEmailAdapter`, `TwilioSmsAdapter`, `NotificationProvider.jsx`, `NotificationsInbox.jsx`, and unread bell UI (`TopBar.jsx`). Password reset `EmailService` SMTP pipeline was preserved untouched.
- **AI-01:** Implemented `AssistantService` (`POST /api/assistant/ask` with `"assistant"` 20/min rate limiter), `OpenAiAssistantProvider` (`AiAssistantOptions`), deterministic `FaqFallback` mode when unconfigured or upstream fails, non-clinical read-only `ClinicFacts` + own upcoming patient summary, and explicit safety guardrails rejecting medical diagnosis, prescriptions/dosages, cross-patient records, secrets/SQL, and autonomous appointment mutations. Added collapsible `ClinicAssistant.jsx` in `Shell.jsx` / `TopBar.jsx`.

| Check | Observed result |
|---|---|
| Backend Release build | `dotnet build DepiProject.sln -c Release --no-restore -m:1` passed with 0 warnings and 0 errors |
| Backend SQL integration & unit tests | `dotnet test DepiProject.sln -c Release --no-build -m:1` passed **59/59** SQL integration tests (`MediCare.IntegrationTests.dll`) and **35/35** unit tests (`MediCare.UnitTests.dll`), 0 failed, 0 skipped |
| Frontend lint, tests & production build | `npm run lint` clean; `npm test` passed **40/40** tests across 8 Vitest files; `npm run build` transformed 2,043 modules into `dist/` |
| Total automated tests | **134 passing tests** (59 SQL integration + 35 backend unit + 40 frontend) |
| EF Core & 14→15 upgrade | `dotnet-ef` 10.0.15 reported 15 migrations (latest `20261211113824_NotificationsAndDelivery`) and zero pending model changes. Fresh install verified indexes and constraints. Populated 14→15 upgrade preserved existing seed records cleanly |
| SignalR, Clock Reminders & Fake Providers | SQL integration + unit tests verified live WebSocket SignalR recipient isolation, controlled `TimeProvider` 24-hour reminder window, cancelled/expired reminder prevention, clinic-only patient exclusion, retry resilience, and fake HTTP SendGrid/Twilio/OpenAI adapters without external traffic |
| Browser-to-SQL Acceptance (`msg_ai_browser_acceptance.mjs`) | Headless Chrome → `dist/` → Release Kestrel (`Notifications__PollSeconds=1`) → disposable LocalDB passed end-to-end journey: patient booking, SQL `Notifications`, live SignalR badge & inbox update, cross-reload read persistence, cancellation live alert, `FaqFallback` clinic answer, `SafetyGuard` diagnosis/prescribing refusal with zero DB mutations, and cross-patient isolation (`404`) |
| Swagger & DB safety | `SwaggerGeneratesDocumentAndUiWithAllDeskRoutes` verified `/swagger/v1/swagger.json` & `/swagger/index.html` HTTP 200 including `/api/notifications`, `/api/notifications/read-all`, and `/api/assistant/ask`. All disposable DBs dropped; `MediCare_ManualDev` untouched |

Verified tree checkpoint: `refs/checkpoints/msg-ai-mvp`. External email/SMS/LLM providers are contract-verified via fake adapters only; live third-party delivery remains pending external credentials and final release (`REL-01`).

## FINAL-01 MVP Integration Audit — 11 December 2026

Completed cross-role workspace audit (`Patient`, `Doctor`, `Receptionist`, `Manager`), security checks, academic traceability reconciliation, `P0`–`P3` UI backlog classification, and owner manual acceptance preparation (`MANUAL_ACCEPTANCE_GUIDE.md`) on top of `refs/checkpoints/msg-ai-mvp`:
- **P0 Security Fix (`AssistantContracts.cs`):** Kept caller-specific `ownUpcomingSummary` strictly local (`Mode = "LocalClinicData"`) so personal patient appointment details are never transmitted to `IAiAssistantProvider`.
- **P1 Integration Fix (`AccountProfile.jsx`, `Shell.jsx`, `roles.js`):** Replaced Patient `profile`/`access` placeholder stubs with live `AccountProfile` metrics & session identity checks (fixing case-insensitive `'patient'` role normalization against `AuthProvider`), added compact overview card on `home`, and removed duplicate `access` sidebar navigation while retaining route fallback.
- **Additional Regression Checks (`NotificationAndAssistantTests.cs`):** Verified disabled-mode SendGrid/Twilio/OpenAI adapters issue zero outbound HTTP calls, verified manager account deactivation revokes existing JWTs on both HTTP `GET /api/notifications` (`401`) and SignalR WebSocket handshake, and verified `LocalClinicData` isolation.

| Check | Observed result |
|---|---|
| Backend Release build | `dotnet build DepiProject.sln -c Release --no-restore -m:1` passed with 0 warnings and 0 errors |
| Backend SQL integration & unit tests | `dotnet test DepiProject.sln -c Release --no-build -m:1` passed **59/59** SQL integration tests and **35/35** unit tests (0 failed, 0 skipped) |
| Frontend lint, tests & production build | `npm run lint` clean; `npm test` passed **40/40** Vitest tests across 8 files; `vite build` transformed 2,044 modules into `dist/` |
| EF Core model drift & migrations | `dotnet-ef` 10.0.15 confirmed 15 migrations (`20261211113824_NotificationsAndDelivery`) and zero pending model changes |
| Browser verification | Headless Chrome (`msg_ai_browser_acceptance.mjs`) verified live `AccountProfile` metrics (`home` & `profile`), live SignalR notifications, read persistence, Assistant `FaqFallback` & `SafetyGuard`, and cross-patient `404` isolation against disposable LocalDB |
| Database safety | All disposable DBs dropped; `MediCare_ManualDev` remained untouched |

Verified tree checkpoint: `refs/checkpoints/final-integration`. Application is ready for project-owner manual testing and subsequent focused `P2`/`P3` UI refinement / `REL-01`.

## FINAL-02 and REL-01 · 12 December 2026

Recovered the FINAL-02 working tree and the Chrome harness with three desktop/mobile screenshots. Antigravity reported 28 successful overflow checks at 360, 768, 1024 and 1440 pixels. The harness and screenshots were recovered; the original task-1120 exit receipt was not independently reproduced. The release changes share the HTTP session predicates with connected notification delivery, close expired hub authentication, keep raw user text out of external AI prompts, and package private storage separately from the public SPA.

## Endpoint-to-frontend audit and focused UI integration · 15 December 2026

The owner authorized proceeding without a five-hour meter reading; no usage amount or remaining-time estimate was available, so none is claimed. Entry branch was `main` at `4f4b387` with `MERGE_HEAD` present (`frontend` merge) and 38 unmerged paths, including conflict markers in the active React import graph. The existing tree, conflict state, and checkpoint refs were inspected before edits. No merge conflict was resolved or overwritten.

Completed a source-grounded inventory of all 19 API controllers, DTOs, service contracts, mapped health endpoint and SignalR hub. The complete endpoint/request-response/role/page/API-caller matrix is [API_FRONTEND_MAPPING.md](API_FRONTEND_MAPPING.md). It distinguishes caller presence from runtime verification and records the existing overlapping regex/explicit Desk routes observed in the current branch.

Implementation in this working tree adds the dedicated role-routed Assistant view, conversation reset/retry/loading/safety disclosures, Manager directory and specialization administration, exact-time doctor availability search, `WorkingHours` list/edit and `DoctorVacations` update calls, a patient booking-receipt detail, and explicit doctor/patient clinical record reads. New API route builders in `src/logic/api.js` are used by the new flows. No backend contract or migration was changed. CSS Modules use theme tokens for new feature styling; the prior global design-system files and existing merge-owned changes were left intact.

| Check | Observed outcome |
|---|---|
| Workspace diagnostics | No diagnostics reported in the edited React/JS modules checked (`ClinicAssistant`, `ManagerDirectoryAdmin`, `ScheduleSettings`, `ClinicalWorkspace`, `AppointmentWorkspace`, `PatientRecordsHub`, `AvailabilitySearch`, `Shell`, `TopBar`, `roles.js`, `api.js`). |
| Merge integrity | Merge completed as `d963528` (`Merge branch 'frontend'`). `git diff --name-only --diff-filter=U` is empty, merge metadata is gone, and the recursive `src/` scan found no conflict markers. API-wired main versions were kept for overlapping live workflows; incoming frontend-only files including `WorkspaceContent.jsx` were retained. |
| Targeted changed-file lint | `npx eslint` over the 11 edited JS/JSX modules passed before dependency restoration was attempted. |
| Repository lint | Initial `npm run lint` failed on 14 existing conflict-marker parse errors and one temporary Shell `useState` error; Shell import was fixed. A later full lint could not start after `npm ci` failed. |
| Vitest | `npm test` ran 9 files: 7 passed with 41 tests; 2 suites failed before resolution because of missing local `luxon` and a merge marker in `DoctorDirectory.jsx`. Not rerun after merge resolution. |
| Production build | `npm run build` passed after merge resolution; 2,057 modules transformed. Vite emitted a non-failing chunk advisory for a bundle over 500 kB. |
| Dependency restoration | `npm ci --no-audit --no-fund` failed with Windows `EPERM` unlinking `node_modules/@esbuild/win32-x64/esbuild.exe`, held open by the prior esbuild process. The build was later run successfully with no Node/esbuild process present. |
| Browser/API/backend | Not run. No SQL database or backend test was used. |
| Database/migrations | No changes and no database operations. `MediCare_ManualDev` was not touched. |

Remaining: rerun `npm run lint` and `npm test` after dependency restoration, then verify API/browser workflows using the dedicated disposable SQL conventions. No controller action is currently marked as missing a frontend caller in the audit; readiness and Development Swagger are infrastructure endpoints, not user-workspace screens. No checkpoint was created in this continuation.
