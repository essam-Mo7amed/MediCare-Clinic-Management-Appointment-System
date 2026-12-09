# Engineering progress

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
