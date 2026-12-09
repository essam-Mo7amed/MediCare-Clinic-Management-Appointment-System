# MediCare current-state technical audit

**8 December 2026 · development · 00a6802**  
Evidence comes from the tracked checkout, the EF model and migrations, a fresh restore and build, existing tests, and synthetic requests to an isolated API. “Database” below means the schema reproduced from this commit. The state of any existing clinic database or deployment remains unknown.

## 1. Executive summary

The merge brought together three independent histories: planning documents, a React demonstration, and an ASP.NET Core API. They coexist in one repository. A patient can register through the API, a manager can approve a doctor, and the API can compute availability from SQL Server. We verified those paths with disposable data. A patient using the React interface cannot complete that same workflow against the API. Its role switch and forms operate on fixtures and component state.

| Decision-relevant observation | Evidence | Consequence |
|---|---|---|
| API compiles and starts with a migrated database and bootstrap settings | Zero compiler warnings or errors. Seven migrations applied. HTTP results in §11 | There is a working foundation for account and directory flows |
| The production web bundle fails | Missing CSS import, `src/features/reception/AttendanceDialog.jsx:7` | All four workspaces share the broken import graph |
| A second defect affects booking even if bundling succeeds | `src/features/patient/BookingDialog.jsx:34` reads an undeclared variable during render. `src/components/layout/Shell.jsx:85` mounts the dialog | Closing the modal does not avoid that render |
| Tracked configuration contains signing material and SMTP credentials | `DepiProject/appsettings.json:7`, `:16`, `:23` | Determine where those values were trusted and rotate them. Values are omitted here |
| Appointment storage supports availability reads, with no booking action or database overlap invariant | `DepiProject/Data/DepiDbContext.cs`, `DepiProject/Controllers/AvailabilityController.cs:77` and action inventory | Booking, concurrent reservation, clinical records, billing and release controls cannot be certified as product features |

## 2. Development environment

Windows x64 build 26200. Installed SDKs 9.0.321, 10.0.115 and 10.0.401. The last was selected, with MSBuild 18.9.11. No global.json or installed .NET workloads. Installed x64 Microsoft.NETCore.App runtimes 6.0.36, 8.0.31, 9.0.23, 10.0.12 and 10.0.15. Microsoft.AspNetCore.App and Microsoft.WindowsDesktop.App each have 8.0.31, 9.0.23, 10.0.12 and 10.0.15. x86 installation registered separately. One Web SDK project targets net8.0 with nullable reference types and implicit usings enabled.

| Direct NuGet dependency | Requested and resolved |
|---|---|
| Microsoft.AspNetCore.Authentication.JwtBearer | 8.0.34 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 8.0.34 |
| Microsoft.EntityFrameworkCore | 8.0.34 |
| Microsoft.EntityFrameworkCore.SqlServer | 8.0.34 |
| Microsoft.EntityFrameworkCore.Tools (private build dependency) | 8.0.34 |
| Swashbuckle.AspNetCore | 6.6.2 |

SQL Server via UseSqlServer and ConnectionStrings:DefaultConnection. The tracked connection uses integrated authentication and trusts the server certificate. Launch profiles support Kestrel HTTP 5001, HTTPS 7214, and IIS Express. Swagger is development-only. User Secrets ID is declared in the csproj. External secret stores and their contents were outside this review.

Node 24.14.1, npm 11.12.1, Git 2.48.1.windows.1, SQLCMD and SQL Server 2025 LocalDB 17.0.4025.3 available. Global dotnet-ef 11.0.0 differs from project EF 8.0.34. Other installed CLI tools include Coverlet, ReportGenerator, CSharpier, ASP.NET code generator, SQL cache and ABP Studio. The EF verification used the project's own EF runtime. Vite 6.4.6, React and React DOM 18.3.1, Router 7.18.7, React Bootstrap 2.10.10, Bootstrap 5.3.9, Lucide 0.468.0, both font packages 5.3.1, Vitest 5.1.2, ESLint 9.39.5 and Prettier 3.10.2 resolved from the lockfile.

Git origin is https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System.git. Local main and development and their origin-tracking refs pointed at 00a6802. Remote-tracking frontend was de0ac9f, Auth-branch de1ffa0 and doctors-specializations-management 4a5490e. The working tree was clean on entry. The document history reaches 45edb29, frontend proceeds from b853547 through prototype, shell, rules and patient journeys to the handoff, and backend proceeds from 6ea4a05 through doctor administration. f00ebb9 and 00a6802 merge those histories. These are local ref observations at audit time.

## 3. Project structure

The complete tracked file inventory is grouped by directory in Appendix D. `Documents/` holds four planning, literature, requirements and design PDFs. `docs/ui-ux/` holds prior design and traceability notes. These capture intent and history. For example, the final retention note in `docs/ui-ux/open-decisions.md` predates the backend merge. The actual React entry is root `index.html`, while the older static entry is now under `legacy/`.

| Root | Responsibility |
|---|---|
| DepiProject.sln → DepiProject/DepiProject.csproj | Single Web API assembly. Controllers, DTOs, identity, database mapping, migrations and SMTP all compile together |
| src/main.jsx → App.jsx | Vite SPA, hash routing, shared providers and UI. Role screens live in features, reusable presentation in components, pure rules in logic |
| legacy/ | Separate vanilla HTML/CSS/JS clinic prototype with its own sample data, dialog actions, validation, print and rendering. Outside the active React entry |
| Root JS tooling | npm lockfile and scripts, Vite alias and node test discovery, ESLint, Prettier. Separate build lifecycle from MSBuild |

## 4. Architecture and dependencies

HTTP → MVC binding/DTO validation → controller → scoped Identity managers and/or DepiDbContext → SQL Server. Recovery also calls scoped IEmailService → EmailService → SMTP. The controllers own orchestration, projections, business rules, status mapping and often transaction boundaries. There are zero application ProjectReference edges, no separately implemented repositories, repository interfaces, Unit of Work class, domain services, application factories or design-time context factory. EF DbSet and scoped DbContext supply querying, change tracking and SaveChanges. Explicit transactions span Identity and profile writes. There is no evidence that an architectural rule requires extra layers.

`DepiProject/Program.cs:29` registers the scoped DbContext. Identity registers scoped UserManager, RoleManager and EF stores. EmailSettings is bound through options and IEmailService registered scoped. EmailService injects IOptions and creates/disposes its own SMTP client and message per send. Startup creates independent scopes for bootstrap. MVC instantiates controllers per request. The host configures bearer authentication, authorization, HTTPS redirection and Swagger, with authentication before authorization. No custom middleware, exception translation, rate limiter, SPA hosting, CORS policy or health check is registered. IgnoreCycles can suppress cycles when entities are serialized. Several actions instead use narrow response projections.

Frontend direction is router → role shell → feature components → demo context/reducer and pure helpers. The two application graphs meet neither through project references nor through an HTTP client. Shared provider state mixes clinical, visit, booking, financial and contact concerns. React routes encode a role selection rather than an authenticated principal. An API gateway or same-origin reverse proxy is possible externally but has no tracked configuration here.

## 5. Database analysis and ERD

Appendix A lists columns, nullability, actual SQL types, keys and indexes from the final SQL Server model snapshot. Appendix B gives DTO constraints. Database columns and DTO validation have different scopes. For example, a 500-character vacation-reason limit applies at input, while the database stores nvarchar(max). Identity code normalizes names and enforces unique email at the application level. The database has a nonunique normalized-email index and a unique filtered normalized-username index. Patient contact fields duplicate Identity fields and can drift. Optional patient UserId permits a patient record without an account. Unique user links are independent across patients and doctors. The reviewer FK references a user without a role constraint in SQL.

```mermaid
erDiagram
    AspNetUsers |o--o| Patients : "optional account"
    AspNetUsers ||--o| Doctors : "doctor account"
    AspNetUsers |o--o{ Doctors : reviews
    Specializations ||--o{ Doctors : classifies
    Doctors ||--o{ WorkingHours : schedules
    Doctors ||--o{ DoctorVacations : takes
    Doctors ||--o{ Appointments : attends
    Patients ||--o{ Appointments : books
    AspNetUsers ||--o{ PasswordResetOtps : requests
    AspNetUsers ||--o{ AspNetUserRoles : assigned
    AspNetRoles ||--o{ AspNetUserRoles : includes
    AspNetRoles ||--o{ AspNetRoleClaims : grants
    AspNetUsers ||--o{ AspNetUserClaims : has
    AspNetUsers ||--o{ AspNetUserLogins : links
    AspNetUsers ||--o{ AspNetUserTokens : holds
```

`DepiProject/Data/DepiDbContext.cs:29` first calls base Identity mapping. Restrict on account/profile, reviewer, specialization, OTP, and both appointment parent links. Doctor deletion cascades to hours and vacations. Identity dependent records use cascading FKs. Status is an integer: appointment Pending/Confirmed/Cancelled/Completed = 0/1/2/3, doctor Pending/Approved/Rejected = 0/1/2. DayOfWeek is an integer and intervals use SQL time or datetime2. CLR initializers set many active flags and creation times. They should not be read as general SQL defaults.

Migrations in order: InitialClinicDatabase creates Identity and patient/doctor/specialization records, passReset adds OTP state, AddDoctorReviewInformation adds reviewer and decision data, AddDoctorCity adds required City with an empty-string backfill, AddWorkingHours and AddDoctorVacations add schedules, and AddAppointments adds patient–doctor intervals. All seven Up migrations ran on an empty isolated instance and the runtime reported no pending model changes. No fixture data migration or specialization seed identified. On launch the app creates four roles and provisions or assigns the configured initial manager. Upgrade of populated databases and Down migrations were outside the run.

No SQL check constraint enforces valid status, day, positive interval or non-overlap. No appointment slot uniqueness, temporal exclusion, application-level write lock, or domain concurrency token appears. Identity's own concurrency stamps serve a different scope. Working-hours and vacation overlap checks are separate reads before saves. Two concurrent writers could both pass. No test created conflicting reservations.

## 6. Backend implementation

Appendix C catalogs every controller action with route, authorization, line and verification status. The following describes the shared behavior for each action group.

| Controller | Responsibilities, persistence and limitations |
|---|---|
| Auth | Uses UserManager, context, email and configuration. Patient registration atomically creates account, role and patient. Doctor application checks active specialization and creates a pending profile in a transaction. Login checks credentials, active status, profile and eligible roles. Reset actions coordinate request state, time limits, email and Identity reset. The same class contains RNG, HMAC, constant-time comparison and JWT generation |
| Manager | Class-wide Manager gate. Receptionist provisioning checks existing email and role, creates user, assigns role and attempts compensating deletion on failure. Pending list projects contact and specialty data. Review checks pending status and manager identity, requires a rejection reason and transacts the approval role grant and decision. Initial pending-state check occurs before the transaction |
| Doctors | Public list, detail, text, specialization, city and interval searches project the directory DTO. The common active user/doctor/specialization and approval predicate is repeated. Manager update validates specialty, updates profile and account display name. Deactivation changes both active flags. Results are unpaged |
| Specializations | Public ordered active list and detail. Detail can return an inactive row. Manager trims names, rejects duplicates, writes updates and soft-deactivates. Unique index protects duplicate names, but a concurrent collision can still surface as a database exception |
| WorkingHours | Public ordered schedule for active doctor. Manager creates/updates weekly intervals, rejects inverted/overlapping periods, deletes by ID. Adjacent intervals allowed. Create checks doctor active. Update reads the period directly |
| DoctorVacations | Public list includes dates and reason. Manager creates/updates inclusive whole dates, rejects past starts and overlaps, deletes by ID. Schedule changes do not reconcile existing appointments |
| Availability | Anonymous date and slot-duration query, default 30, range 5–240 minutes. Reads approved active doctor, weekly hours, vacation and intersecting pending/confirmed appointments. Generates contiguous slots per period and excludes overlaps. Does not reserve a slot |

The only custom service interface is IEmailService.SendOtpAsync. EmailService depends on EmailSettings, constructs an HTML message, and awaits SMTP inline. There is no queue, retry worker or durable delivery receipt. No Razor ViewModels or server-side view rendering. Request/response contracts include two appointment DTOs with no corresponding write/read controller. No explicit NotImplementedException or outstanding TODO/FIXME marker surfaced in the application scan. Missing behavior is evident in absent routes, simulated handlers and integration gaps. The Swagger setup contains a commented predecessor, and the sample HTTP file still calls an unmapped weatherforecast route.

## 7. Authentication and authorization

`DepiProject/Program.cs:94` configures Identity with unique email, optional confirmation, EF stores and default token providers. Password composition otherwise uses framework policy. Registration DTOs also require email, phone, a matching confirmation and 8–100 password characters. Reset requires a matching password of at least eight. Login calls CheckPasswordAsync directly at `DepiProject/Controllers/AuthController.cs:235`. There is no SignInManager lockout-on-failure path, MFA challenge or sign-in rate limiter here. Confirmed email is not required.

The API signs one-hour HS256 tokens containing user ID, full name, email and each role. It validates issuer, audience, signing key and lifetime. RequireHttpsMetadata is false, while the app requests HTTPS redirection. No refresh endpoint, JWT revocation or per-request active-account/security-stamp check appears. Doctor and patient activity checks apply at login. Manager actions require the Manager role. Public directory endpoints reveal selected profile fields. There are no protected patient-record, visit, prescription or document endpoints on which patient ownership or clinician assignment can be verified. Client role switching only changes the presentation. For example, src/features/doctor/ClinicalWorkspace.jsx:11 joins all demo visits to appointments and selects the first in-consultation or finished visit. It never matches the signed-in doctor. This is a synthetic-data boundary that must be revisited before wiring live records.

Recovery generates a six-digit cryptographic OTP, stores a keyed HMAC, uses constant-time comparison, expires codes after five minutes, caps failures at five per request and spaces resends by 60 seconds. Verification records a ten-minute reset window. Identity performs the password change. The same pre-verification request ID remains the credential accepted after verification. The forgot action returns different response shapes depending on eligibility, and issuing a fresh request has no equivalent cooldown. Record mutation, SMTP delivery and Identity password change are not one atomic operation. See `DepiProject/Controllers/AuthController.cs:310`, `:380`, `:452`, `:531`, `:583` and `:625`. No real recovery message or third-party account was used.

## 8. Feature inventory

Status applies to the stated boundary. **COMPLETE** means the described success path was exercised, **PARTIAL** means a substantive step is missing, **BROKEN** means observed failure or a directly demonstrable code defect, and **UNVERIFIED** means implementation exists without successful execution here. An API-only success does not certify the corresponding screen. Appendix C gives status per action. All UI rows below share the bundle blocker.

| Feature and relevant files | Intended user workflow and implemented rules | Persistence, access and status |
|---|---|---|
| Account enrollment and access · AuthController, ManagerController, AuthScreen | Submit patient data → role/profile → login. Apply as doctor → manager review → role → login. Manager provisions reception account. DTO and Identity checks described in §7 | **COMPLETE** for these tested API paths. SPA sign-in, signup, recovery and profile completion are **PARTIAL**, simulated with local feedback |
| Password recovery · AuthController, EmailService | Issue request → email code → verify → choose password. Invalidated predecessors, expiry and retries tracked in SQL | **UNVERIFIED** end to end. Public actions, per-request limits only |
| Directory and staff administration · DoctorsController, SpecializationsController, ManagerStaffAdmin | Manager adds specialty, approves doctor, can edit/deactivate profiles. Public users browse or filter visible doctors | **COMPLETE** specialty creation, doctor approval and public directory list on isolated API. Other actions in Appendix C. Manager UI displays toast-only staff actions |
| Schedule and availability · WorkingHoursController, DoctorVacationsController, AvailabilityController | Manager enters intervals/vacation → visitor asks for slots. Stored in SQL and checked against existing appointments | **COMPLETE** create-hour, create-vacation and basic availability path. Update/delete, booked-slot scenarios and range search **UNVERIFIED** |
| Landing, role entry, navigation and theme · LandingScreen, BookingPreview, Shell, ThemeContext | Preview synthetic doctor/time → choose role → hash route. Desktop sidebar/mobile navigation, light/dark preference | **PARTIAL** client presentation. Browser theme preference in localStorage. No authenticated role binding |
| Patient home, directory and booking · PatientHome, DoctorDirectory, BookingDialog, useBookingFlow | Select doctor/time → review fee and terms → confirm or follow up. Uses example clock, slot windows, fixed fixtures and client submit lock | **BROKEN** booking dialog render. No reservation endpoint. Local confirmation creates a short demo reference and updates the reducer |
| Cancellation and rescheduling · PatientAppointments, AppointmentActionDialog, logic/cancellation.js and reschedule.js | Inspect booking, evaluate 24-hour cutoff, retain original on lost replacement, or change status/time. Handler uses a fixed example original start | **PARTIAL** local changes only, no persistent patient identity or appointment ownership |
| Patient records, printing, inbox, profile · PatientRecords, PrescriptionPrintDialog, PatientInbox, PatientProfile | Inspect released examples, open print preview, mark messages read, edit profile fields | **PARTIAL** synthetic data and browser print. No record retrieval, ownership enforcement, delivery or profile write API |
| Front desk and waiting · ReceptionDesk, ReceptionRegistration, CheckInDialog, AttendanceDialog, ReceptionWaiting, StaffCancellationDialog | Duplicate review and assisted booking, same-day check-in, queue, attendance/no-show and staff cancellation with contact work | **PARTIAL** fixture-driven operations. Client rules restrict status and timing. No reception patient/attendance endpoints. Attendance import blocks production build |
| Outreach · ContactWork | Record attempt, declined/unreachable/agreed outcome and changed-slot scenario | **PARTIAL** contact reducer updates. Agreement creates no replacement appointment. No call or message sent |
| Collections and adjustments · CollectionDialog, FinanceTotals, ReceptionCollections, ManagerFinance | Review charges, enter payment amount/method or refund, validate positive amount and upper bound, display net and outstanding | **PARTIAL** client ledger. No payment gateway, database ledger, immutable audit trail or server authorization |
| Doctor schedule, consultation and follow-up · DoctorSchedule, Consultations, DoctorFollowup | Propose schedule, start checked-in encounter, finish consultation, recommend follow-up with author and terms | **PARTIAL** simulated proposals, visit and follow-up reducer. No visit or recommendation table, assignment check or cross-client locking |
| Notes, prescriptions and files · ClinicalWorkspace, ClinicalNoteEditor, PrescriptionEditor, ClinicalDocuments | Validate sections, finalize and amend notes, finalize/supersede/void prescription, select and preview file release | **PARTIAL** component/context state. Extension and size checks only. No medical-content persistence, signed release, private download or version custody |
| Manager operations and decisions · ManagerOverview, ManagerSchedule, ManagerStaffAdmin, shared reception components | View synthetic metrics, refresh affected set before deciding on schedule impact, preview staffing | **PARTIAL** local flags, fixtures and messages. API doctor-application decisions exist separately. No backend schedule-proposal workflow |
| Settings and reporting · ManagerSettings, ManagerReports | Validate timezone, hours, notice and horizon, select period/dimension, preview table and export | **PARTIAL** local form checks. Reports show synthetic values and export feedback without generating a file |
| Pure business-rule library · src/logic/*.js | Booking limits/grid/intervals, cancellation cutoff and replacement preservation, clinical input, operational transitions and finance arithmetic | **COMPLETE** for the 29 asserted examples. Node tests exercise individual rules without calling the UI or SQL |
| Historical vanilla prototype · legacy/index.html, legacy/assets/app.js and styles.css | Separate entry with role navigation, dialogs and example workflows including collection, amendment, reschedule and print | **UNVERIFIED** standalone browser behavior. No role in the Vite production app |

## 9. Frontend implementation

There are no .cshtml views, Razor layouts/partials, MVC rendering controllers or Razor Pages. React Router provides a landing route, `/workspace/:roleId/:pageId` and fallback. The shell validates role/page identifiers. WorkspaceContent dispatches patient, receptionist, doctor and manager pages and has a generic fallback card. Global providers mount theme, demo data and toast state. Bootstrap CSS loads before local tokens, overrides, motion and print styles. React Bootstrap supplies forms, modals and controls. CSS Modules scope component styles. Active-app fonts are bundled, while the legacy HTML references Google Fonts.

Accessibility affordances include visible focus styles, labeled groups, described-by validation errors, live status text, keyboard-operable buttons, print rules and reduced-motion CSS. Sidebar and bottom navigation switch at 768px. FormField clones its immediate child, so wrapper elements can receive ARIA attributes intended for a nested input, e.g. the password wrapper in `src/features/auth/AuthScreen.jsx:107`. The input declares some attributes separately. Landing navigation requests smooth scrolling in JavaScript. Keyboard flows, focus restoration, zoom, small-screen clipping, contrast and assistive technology behavior need a running bundle for verification. No visual compliance claim can be made from the styles alone.

The directory, dashboard metrics and clinical screens can appear populated immediately because their data is synthetic. AuthScreen explicitly discloses simulated sign-in. PatientRecords shows example content independently of clinical mutations. ManagerReports simulates export, and several navigation pages reuse PatientInbox across roles. This limits role-specific feedback and prevents end-to-end validation through the primary UI.

## 10. External integrations

| Integration | Implementation and evidence |
|---|---|
| SQL Server | EF Core SQL Server provider, integrated connection in base settings, database required before the HTTP listener. Isolated startup verified |
| Email | SMTP with configured credentials, port 587 and SSL enabled in tracked settings. Used for OTP only. No delivery test or credential-validity check |
| SMS, SignalR, background jobs | No provider, hub/map, queued worker or scheduled job found. Contact attempts and inbox entries use client state |
| Files and medical documents | HTML file selection accepts PDF/JPEG/PNG. Pure helper limits filename extension and size to 10 MiB. No content inspection, malware scan, upload API, private object storage, authorized read or durable release. ProfileImageKey is a string reference |
| Calendars | Database-backed weekly intervals and vacations plus frontend schedule views. No external calendar sync, invites or subscriptions |
| Analytics, payments and cloud | Synthetic reports and local finance arithmetic. No tracked telemetry SDK, analytics exporter, payment processor or cloud SDK integration identified |
| CI/CD and deployment | No tracked Actions workflows, deployment manifests, containers or infrastructure configuration. Launch profiles support local development. Live hosting, reverse proxy, TLS and off-repository pipelines unverified |

## 11. Build and test results

Builds ran from a temporary copy produced by `git checkout-index --all --prefix=<temporary-directory>/` after checking for uncommitted files. This kept packages, bin/obj, test outputs, and the temporary verification harness outside the working tree. All requests used synthetic identities. No shared database was contacted or migrated.

| Command or probe | Observed result |
|---|---|
| `git status -sb`, `git log --all --oneline --decorate -25`, `git ls-files` | Clean tracking branch on entry, merged history, 245 tracked files |
| `dotnet --info`, `dotnet tool list -g`, `sqllocaldb versions`, `node -v`, `npm -v`, `git --version` | Environment in §2 |
| `dotnet build DepiProject.sln --nologo --verbosity quiet` | Exit 0, 0 warnings, 0 errors, 36.94 s including restore |
| `dotnet list DepiProject.sln package`, `npm ls --depth=0` | Direct dependency versions in §2 |
| `dotnet test DepiProject.sln --no-build --verbosity normal` | Exit 0, solution validation only. No test project, discovered tests or backend test results |
| `dotnet run --project DepiProject --no-build --no-launch-profile` with intentionally unreachable loopback SQL endpoint | Exit 1, SQL error 10061 at RoleExistsAsync, Program.cs:167. Confirms database availability is a startup dependency |
| `sqllocaldb create <unique-instance> -s`, `dotnet run --project AuditHarness` | Temporary harness referenced the unmodified API project and called MigrateAsync on a fresh AuditOnly database. Seven applied migrations, HasPendingModelChanges false |
| `dotnet bin/Debug/net8.0/DepiProject.dll`, Production, loopback HTTP, isolated DB, synthetic manager settings and signing keys | Seed completed, API served requests. No launch profile, shared secrets or real email service needed for exercised flows. Process stopped and named LocalDB instance stopped/deleted after the run |
| `npm ci --no-audit --no-fund` | Exit 0, 334 packages. npm warned ESLint 9.39.5 was deprecated and Node warned certificate verification was disabled in the environment |
| `npm test` | Exit 0. Five files, 29 passing tests: booking 7, cancellation/reschedule 5, clinical/settings/documents 7, finance 3, operational 7. No coverage percentage measured |
| `npm run build` | Exit 1 after 1,963 modules transformed. Rollup could not resolve AttendanceDialog.module.css. Local import inventory found this stylesheet missing |
| `npm run lint` | Exit 1, 18 errors and one hook-dependency warning. BookingDialog contains repeated undeclared followupRecommendation references and an unused prop. ContactWork declares an unused contact. ManagerReports.jsx:39 triggers jsx-a11y/no-noninteractive-tabindex on its focusable report region |

### Synthetic API requests

| Workflow sequence | Actual response and observation |
|---|---|
| Bootstrap manager login → create specialty | 200 with usable bearer token → 201; returned specialty ID used in application |
| Register patient → login → request manager-only pending list | 200 → 200 → 403 |
| Apply doctor → manager lists pending → manager approves → doctor logs in | 200 → 200 → 200 → 200 |
| Public doctor directory | 200; one approved doctor returned |
| Add 09:00–10:00 working hour → query next-day default availability | 201 → 200; two slots |
| Add vacation covering the same day → query availability again | 201 → 200; zero slots |
| Manager provisions receptionist | 200. Subsequent receptionist login was outside this run |

These observations cover one sequential path. They do not establish coverage for every response field, rollback, authorization branch, conflicting reservation, concurrent mutation, SMTP delivery or deployed environment.

## 12. Security findings

Severity expresses potential impact under the stated conditions. Static findings were assessed defensively. No attack or credential-use test was performed.

| Severity | Finding and evidence | Impact and review priority |
|---|---|---|
| Critical if trusted by a deployment | Symmetric JWT signing material is in tracked configuration. Program.cs:127 and AuthController.cs:651 use the configured key to validate and sign. Also see DepiProject/appsettings.json:7 | Anyone with the same trusted key would share signing authority for role-bearing tokens. Establish deployment exposure and rotation history first |
| High | Tracked SMTP password and OTP HMAC key, DepiProject/appsettings.json:16 and :23. EmailService.cs:48 consumes mail credentials | Potential mail-account abuse and loss of OTP-key secrecy. Credential validity and external access remain unverified |
| High | Reset completion relies on a previously issued request ID plus database verification flags. Verification returns the same identifier. AuthController.cs:368, :512, :531 | Knowledge of that original identifier can confer reset authority during the verified window. Review independent post-verification proof and atomic consumption |
| High | Public vacation DTO includes free-text reason, DoctorVacationsController.cs:21. Doctor reads also expose email/phone, DoctorsController.cs:31 | Reasons can contain private staff information. Confirm public directory contact policy and minimize the vacation response |
| High | Authentication and recovery lack service-level throttling. AuthController.cs:235, :310, :400, :479 | Password checks do not count login failures through lockout. Fresh recovery requests can invalidate pending codes and cause repeated mail. Concurrent OTP attempts have no domain concurrency token |
| Medium | Account discovery through different recovery payloads, AuthController.cs:317 and :368 | A generic message is accompanied by request metadata only in the eligible branch. Registration also reports existing email |
| Medium | Issued JWT remains valid through expiry absent another server-side check, Program.cs:116 and AuthController.cs:657 | Deactivation, password reset or role removal may leave earlier claims usable. Lifetime is nominally one hour plus validator clock tolerance |
| High for operational use | Appointment and schedule writes lack a cross-request overlap guarantee. WorkingHoursController.cs and DoctorVacationsController.cs check then write. Appointment migration has ordinary FK indexes | Schedule conflicts can enter under races. No current API books appointments. Future multi-user reservations cannot rely on an availability read or React submit lock |
| Medium | Public schedule queries disagree on active/approval scope and busy statuses. AvailabilityController.cs:39, :77 versus DoctorsController.cs available action | Inconsistent visibility and slot answers. The slot generator can return elapsed slots on the current day, and completed appointments are treated differently by the two searches |
| Medium | Local SQL certificate trust, and npm install reported disabled TLS verification | Review actual deployment and build-agent trust. The Node warning is a host observation, not evidence of a committed npm setting |
| Medium | List/search queries are unpaged. Per-slot conflict calculation rescans a materialized appointment list, AvailabilityController.cs:77 | Latency and memory can grow with dataset size. Date expressions and substring matches merit execution-plan review |
| Low | Inconsistent response shapes, direct entity responses and repeated projections | Contract changes are harder to track. Sensitive data exposure assessment should include future navigations and DTO changes |

Queries reviewed use EF LINQ and Identity stores. No application raw SQL construction from request values surfaced. No live injection testing was performed. The current file picker does not transmit medical documents. The absence of medical storage, per-resource authorization and access auditing is a blocker to handling real records, rather than evidence that actual records were disclosed.

## 13. Technical debt

- Controller size and mixed responsibilities are most pronounced in AuthController. Identity orchestration, cryptography, delivery and HTTP response formatting change for different reasons. IEmailService and pure JS rules already offer testable boundaries.
- Directory projections and schedule checks are duplicated. Working-hours and vacation create/update repeat rules. Differences in filtering already produce observable semantic drift from the source. SQL and client rules also use different time bases, vocabulary and levels of precision.
- DateTime.Now, DateTime.Today, UTC dates and synthetic December timestamps coexist. The API has no explicit clinic-zone policy. The frontend uses attendance and consultation statuses beyond the four-value database appointment enum.
- Validation and database constraints diverge. Required attributes on nonnullable value types cannot by themselves detect omitted input that becomes zero/false. Some date ranges, enum values and time bounds have only partial protection. There are few bounded domain text columns.
- Catch-and-rethrow after rollback preserves rollback intent. Other failures can surface as generic 500s. Email errors conflate delivery and persistence, and receptionist compensation does not check deletion success. No structured business audit or request correlation implementation was identified.
- Auth roles use repeated string literals and approval checks sometimes compare enum text. Folder naming and casing vary (Model/password, DTOs, passReset). The versioned .csproj.user and obsolete .http request add workstation-specific or misleading material.
- The architecture has strengths worth preserving in comparison: async EF access, narrow read projections on doctor listings, relational FKs, transaction use in registration and decisions, explicit DTOs and reproducible pure-rule tests.

## 14. Known blockers

The web production build fails before users can open any workspace. BookingDialog contains an independent render-time defect. The React entry has no API integration, and the backend has no appointment creation, visit, billing or medical-record API. API startup requires a compatible accessible SQL schema, four roles and initial manager email/password/full name, including on later launches (Program.cs:193–212). The app does not apply migrations on startup. Bootstrap also grants Manager to a pre-existing account matching the configured email (DepiProject/Program.cs:216–250). Review provisioning ownership and configuration changes before running against an existing user population. SMTP configuration is a separate dependency for recovery. The checked-in sample weatherforecast request is unsuitable as a health probe.

## 15. Unverified areas

Production schema, migrations already applied, real seed data, external configuration overrides, public exposure of any environment, provider credential validity, SMTP delivery, renewal/revocation behavior in deployment, backup/recovery, SQL execution plans, load and concurrency remain unknown. No business-data dump, external account access, real medical document or production transaction was needed. No browser-based end-to-end or visual/accessibility acceptance pass was possible on the unmodified production bundle. No CI service or external infrastructure was inspected. Requirements compliance is reserved for the subsequent comparison.

## 16. Technical recommendations for the next review

1. Establish which environments trusted the committed secrets. Prioritize credential rotation and access review according to that evidence.
2. Reproduce the two frontend failures in a clean CI job and restore a runnable baseline before assessing UX or API wiring.
3. Use the isolated registration → approval → availability sequence as a candidate integration regression. Add negative authorization, rejection, reset and concurrent-write cases when scope is agreed.
4. Compare each proposed requirement with the API route, persisted entity, actor/ownership rule and UI action it needs. Give appointment writes, clinic time and document release particular attention.
5. Compare database-enforced invariants, transactional boundaries, recovery proofs and public projections with the intended threat model. Decide implementation and architecture only after that comparison.


## Appendix A. Physical data dictionary

SQL types and nullability below describe the migrated model. Nullable CLR reference properties can still form required composite keys. PK means primary key, FK foreign key and UQ unique index. The ORM also creates its migration history table. The two ConcurrencyStamp properties belong to Identity. Domain records have no equivalent token.

### Appointments

Scheduled patient–doctor interval and status. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:25](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L25)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| AppointmentId | int / int | no | PK, SQL identity |
| CreatedAt | DateTime / datetime2 | no | — |
| DoctorId | int / int | no | FK → Doctors |
| EndDateTime | DateTime / datetime2 | no | — |
| Notes | string / nvarchar(max) | yes | — |
| PatientId | int / int | no | FK → Patients |
| StartDateTime | DateTime / datetime2 | no | — |
| Status | int / int | no | — |

Secondary indexes: DoctorId, PatientId.

### Doctors

Provider profile, review state and directory fields. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:63](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L63)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| DoctorId | int / int | no | PK, SQL identity |
| ApprovalStatus | int / int | no | — |
| City | string / nvarchar(max) | no | — |
| CreatedAt | DateTime / datetime2 | no | — |
| DisplayName | string / nvarchar(max) | no | — |
| IsActive | bool / bit | no | — |
| ProfileImageKey | string / nvarchar(max) | yes | — |
| RejectionReason | string / nvarchar(max) | yes | — |
| ReviewedAt | DateTime? / datetime2 | yes | — |
| ReviewedByUserId | string / nvarchar(450) | yes | FK → AspNetUsers |
| SpecializationId | int / int | no | FK → Specializations |
| UserId | string / nvarchar(450) | no | FK → AspNetUsers |

Secondary indexes: ReviewedByUserId, SpecializationId, UQ UserId.

### DoctorVacations

Inclusive doctor absence period. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:119](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L119)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| DoctorVacationId | int / int | no | PK, SQL identity |
| DoctorId | int / int | no | FK → Doctors |
| EndDate | DateTime / datetime2 | no | — |
| Reason | string / nvarchar(max) | yes | — |
| StartDate | DateTime / datetime2 | no | — |

Secondary indexes: DoctorId.

### PasswordResetOtps

Recovery request, verification window and consumption state. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:146](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L146)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| Id | int / int | no | PK, SQL identity |
| ExpiresAtUtc | DateTime / datetime2 | no | — |
| FailedAttempts | int / int | no | — |
| LastSentAtUtc | DateTime / datetime2 | no | — |
| OtpConsumed | bool / bit | no | — |
| OtpHash | string / nvarchar(max) | no | — |
| RequestId | Guid / uniqueidentifier | no | — |
| ResetTokenExpiresAtUtc | DateTime? / datetime2 | yes | — |
| ResetUsed | bool / bit | no | — |
| UserId | string / nvarchar(450) | no | FK → AspNetUsers |
| VerifiedAtUtc | DateTime? / datetime2 | yes | — |

Secondary indexes: UQ RequestId, UserId.

### Patients

Patient contact and optional account link. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:196](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L196)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| PatientId | int / int | no | PK, SQL identity |
| CreatedAt | DateTime / datetime2 | no | — |
| Email | string / nvarchar(max) | yes | — |
| FullName | string / nvarchar(max) | no | — |
| IsActive | bool / bit | no | — |
| PhoneNumber | string / nvarchar(max) | yes | — |
| UserId | string / nvarchar(450) | yes | FK → AspNetUsers |

Secondary indexes: UQ UserId where [UserId] IS NOT NULL.

### Specializations

Directory classification and activation. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:232](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L232)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| SpecializationId | int / int | no | PK, SQL identity |
| Description | string / nvarchar(max) | yes | — |
| IsActive | bool / bit | no | — |
| Name | string / nvarchar(450) | no | — |

Secondary indexes: UQ Name.

### AspNetUsers

Identity account, credentials, flags and extended profile. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:258](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L258)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| Id | string / nvarchar(450) | no | PK |
| AccessFailedCount | int / int | no | — |
| ConcurrencyStamp | string / nvarchar(max) | yes | concurrency stamp |
| CreatedAt | DateTime / datetime2 | no | — |
| Email | string / nvarchar(256) | yes | — |
| EmailConfirmed | bool / bit | no | — |
| FullName | string / nvarchar(max) | no | — |
| IsActive | bool / bit | no | — |
| LockoutEnabled | bool / bit | no | — |
| LockoutEnd | DateTimeOffset? / datetimeoffset | yes | — |
| NormalizedEmail | string / nvarchar(256) | yes | — |
| NormalizedUserName | string / nvarchar(256) | yes | — |
| PasswordHash | string / nvarchar(max) | yes | — |
| PhoneNumber | string / nvarchar(max) | yes | — |
| PhoneNumberConfirmed | bool / bit | no | — |
| SecurityStamp | string / nvarchar(max) | yes | — |
| TwoFactorEnabled | bool / bit | no | — |
| UserName | string / nvarchar(256) | yes | — |

Secondary indexes: NormalizedEmail, UQ NormalizedUserName where [NormalizedUserName] IS NOT NULL.

### WorkingHours

Recurring weekly doctor availability interval. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:333](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L333)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| WorkingHourId | int / int | no | PK, SQL identity |
| DayOfWeek | int / int | no | — |
| DoctorId | int / int | no | FK → Doctors |
| EndTime | TimeSpan / time | no | — |
| StartTime | TimeSpan / time | no | — |

Secondary indexes: DoctorId.

### AspNetRoles

Normalized role catalog. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:360](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L360)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| Id | string / nvarchar(450) | no | PK |
| ConcurrencyStamp | string / nvarchar(max) | yes | concurrency stamp |
| Name | string / nvarchar(256) | yes | — |
| NormalizedName | string / nvarchar(256) | yes | — |

Secondary indexes: UQ NormalizedName where [NormalizedName] IS NOT NULL.

### AspNetRoleClaims

Claims granted through a role. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:387](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L387)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| Id | int / int | no | PK, SQL identity |
| ClaimType | string / nvarchar(max) | yes | — |
| ClaimValue | string / nvarchar(max) | yes | — |
| RoleId | string / nvarchar(450) | no | FK → AspNetRoles |

Secondary indexes: RoleId.

### AspNetUserClaims

Claims attached directly to an account. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:412](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L412)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| Id | int / int | no | PK, SQL identity |
| ClaimType | string / nvarchar(max) | yes | — |
| ClaimValue | string / nvarchar(max) | yes | — |
| UserId | string / nvarchar(450) | no | FK → AspNetUsers |

Secondary indexes: UserId.

### AspNetUserLogins

External-provider login keys. No provider registered here. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:437](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L437)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| LoginProvider | string / nvarchar(450) | no | PK 1 |
| ProviderKey | string / nvarchar(450) | no | PK 2 |
| ProviderDisplayName | string / nvarchar(max) | yes | — |
| UserId | string / nvarchar(450) | no | FK → AspNetUsers |

Secondary indexes: UserId.

### AspNetUserRoles

Account-to-role membership. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:459](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L459)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| UserId | string / nvarchar(450) | no | PK 1, FK → AspNetUsers |
| RoleId | string / nvarchar(450) | no | PK 2, FK → AspNetRoles |

Secondary indexes: RoleId.

### AspNetUserTokens

Identity token storage contract. JWT issuance here does not persist bearer tokens. [DepiProject/Migrations/DepiDbContextModelSnapshot.cs:474](../DepiProject/Migrations/DepiDbContextModelSnapshot.cs#L474)

| Column | CLR / SQL type | Nullable | Key or constraint |
|---|---|---|---|
| UserId | string / nvarchar(450) | no | PK 1, FK → AspNetUsers |
| LoginProvider | string / nvarchar(450) | no | PK 2 |
| Name | string / nvarchar(450) | no | PK 3 |
| Value | string / nvarchar(max) | yes | — |

Secondary indexes: none declared.

## Appendix B. API contracts and validation

ApiController performs binding and DTO annotation validation. Controller-level checks and database behavior are described in §§5–8. Properties without attributes below rely on binding, nullable-reference conventions and downstream checks. Responses also document the data returned to clients.

| Contract and source | Fields and declared annotations |
|---|---|
| AppointmentResponse · [DepiProject/DTOs/AppointmentResponse.cs:5](../DepiProject/DTOs/AppointmentResponse.cs#L5) | `AppointmentId int`; `DoctorId int`; `PatientId int`; `StartDateTime DateTime`; `EndDateTime DateTime`; `Status AppointmentStatus`; `Notes string?` |
| ForgotPasswordRequest · [DepiProject/DTOs/Auth/ForgotPasswordRequest.cs:6](../DepiProject/DTOs/Auth/ForgotPasswordRequest.cs#L6) | `Email string` · Required, EmailAddress |
| LoginRequest · [DepiProject/DTOs/Auth/LoginRequest.cs:6](../DepiProject/DTOs/Auth/LoginRequest.cs#L6) | `Email string` · Required, EmailAddress; `Password string` · Required |
| ResendOtpRequest · [DepiProject/DTOs/Auth/ResendOtpRequest.cs:6](../DepiProject/DTOs/Auth/ResendOtpRequest.cs#L6) | `RequestId Guid` · Required |
| ResetPasswordRequest · [DepiProject/DTOs/Auth/ResetPasswordRequest.cs:6](../DepiProject/DTOs/Auth/ResetPasswordRequest.cs#L6) | `RequestId Guid` · Required; `NewPassword string` · Required, MinLength(8); `ConfirmPassword string` · Required, Compare(nameof(NewPassword)) |
| VerifyOtpRequest · [DepiProject/DTOs/Auth/VerifyOtpRequest.cs:6](../DepiProject/DTOs/Auth/VerifyOtpRequest.cs#L6) | `RequestId Guid` · Required; `Otp string` · Required, RegularExpression(@"^\d{6}$") |
| CreateAppointmentRequest · [DepiProject/DTOs/CreateAppointmentRequest.cs:5](../DepiProject/DTOs/CreateAppointmentRequest.cs#L5) | `DoctorId int` · Required; `PatientId int` · Required; `StartDateTime DateTime` · Required; `EndDateTime DateTime` · Required; `Notes string?` · MaxLength(500) |
| CreateDoctorVacationRequest · [DepiProject/DTOs/CreateDoctorVacationRequest.cs:5](../DepiProject/DTOs/CreateDoctorVacationRequest.cs#L5) | `StartDate DateTime` · Required; `EndDate DateTime` · Required; `Reason string?` · MaxLength(500) |
| CreateReceptionistRequest · [DepiProject/DTOs/CreateReceptionistRequest.cs:6](../DepiProject/DTOs/CreateReceptionistRequest.cs#L6) | `FullName string` · Required; `Email string` · Required, EmailAddress; `Password string` · Required, MinLength(8); `PhoneNumber string?` |
| CreateSpecializationRequest · [DepiProject/DTOs/CreateSpecializationRequest.cs:5](../DepiProject/DTOs/CreateSpecializationRequest.cs#L5) | `Name string` · Required, MaxLength(100); `Description string?` · MaxLength(500) |
| CreateWorkingHourRequest · [DepiProject/DTOs/CreateWorkingHourRequest.cs:6](../DepiProject/DTOs/CreateWorkingHourRequest.cs#L6) | `DayOfWeek DayOfWeek` · Required; `StartTime TimeSpan` · Required; `EndTime TimeSpan` · Required |
| DoctorApplicationDecisionRequest · [DepiProject/DTOs/DoctorApplicationDecisionRequest.cs:6](../DepiProject/DTOs/DoctorApplicationDecisionRequest.cs#L6) | `IsApproved bool` · Required; `RejectionReason string?` |
| DoctorAvailabilityRequest · [DepiProject/DTOs/DoctorAvailabilityRequest.cs:5](../DepiProject/DTOs/DoctorAvailabilityRequest.cs#L5) | `Date DateTime` · Required; `SlotDurationMinutes int` · Range(5, 240) |
| DoctorAvailabilityResponse · [DepiProject/DTOs/DoctorAvailabilityResponse.cs:3](../DepiProject/DTOs/DoctorAvailabilityResponse.cs#L3) | `DoctorId int`; `Date DateTime`; `IsAvailable bool`; `AvailableSlots List<AvailableTimeSlot>` |
| AvailableTimeSlot · [DepiProject/DTOs/DoctorAvailabilityResponse.cs:15](../DepiProject/DTOs/DoctorAvailabilityResponse.cs#L15) | `StartDateTime DateTime`; `EndDateTime DateTime` |
| DoctorListResponse · [DepiProject/DTOs/DoctorListResponse.cs:3](../DepiProject/DTOs/DoctorListResponse.cs#L3) | `DoctorId int`; `DisplayName string`; `Email string`; `PhoneNumber string?`; `SpecializationName string`; `City string`; `ProfileImageKey string?` |
| DoctorRegisterDto · [DepiProject/DTOs/DoctorRegisterDto.cs:5](../DepiProject/DTOs/DoctorRegisterDto.cs#L5) | `DisplayName string` · Required, MaxLength(200); `Email string` · Required, EmailAddress; `PhoneNumber string` · Required, Phone; `Password string` · Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password); `ConfirmPassword string` · Required, Compare(nameof(Password)); `SpecializationId int` · Required; `City string` · Required, MaxLength(100) |
| DoctorVacationResponse · [DepiProject/DTOs/DoctorVacationResponse.cs:3](../DepiProject/DTOs/DoctorVacationResponse.cs#L3) | `DoctorVacationId int`; `DoctorId int`; `StartDate DateTime`; `EndDate DateTime`; `Reason string?` |
| PatientRegisterDto · [DepiProject/DTOs/PatientRegisterDto.cs:5](../DepiProject/DTOs/PatientRegisterDto.cs#L5) | `FullName string` · Required, MaxLength(200); `Email string` · Required, EmailAddress; `PhoneNumber string` · Required, Phone; `Password string` · Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password); `ConfirmPassword string` · Required, Compare(nameof(Password)) |
| UpdateDoctorRequest · [DepiProject/DTOs/UpdateDoctorRequest.cs:5](../DepiProject/DTOs/UpdateDoctorRequest.cs#L5) | `DisplayName string` · Required, MaxLength(100); `City string` · Required, MaxLength(100); `SpecializationId int` · Required; `ProfileImageKey string?` · MaxLength(500) |
| WorkingHourResponse · [DepiProject/DTOs/WorkingHourResponse.cs:4](../DepiProject/DTOs/WorkingHourResponse.cs#L4) | `WorkingHourId int`; `DoctorId int`; `DayOfWeek DayOfWeek`; `DayName string`; `StartTime TimeSpan`; `EndTime TimeSpan` |

## Appendix C. Action-by-action API inventory

Routes use the controller name under /api. COMPLETE covers the path in §11. For availability it covers weekly hours and full-day vacation suppression. Decision verification covers approval. Other branches, booked-slot filtering, and resource mutation under concurrent load remain unverified. All public read and manager-admin APIs are disconnected from the SPA.

| Action and source | HTTP route | Access | Status |
|---|---|---|---|
| RegisterPatient · [DepiProject/Controllers/AuthController.cs:44](../DepiProject/Controllers/AuthController.cs#L44) | `POST /api/Auth/register-patient` | Public | COMPLETE |
| ApplyDoctor · [DepiProject/Controllers/AuthController.cs:132](../DepiProject/Controllers/AuthController.cs#L132) | `POST /api/Auth/apply-doctor` | Public | COMPLETE |
| Login · [DepiProject/Controllers/AuthController.cs:222](../DepiProject/Controllers/AuthController.cs#L222) | `POST /api/Auth/login` | Public | COMPLETE |
| ForgotPassword · [DepiProject/Controllers/AuthController.cs:310](../DepiProject/Controllers/AuthController.cs#L310) | `POST /api/Auth/forgot-password` | Public | UNVERIFIED |
| ResendOtp · [DepiProject/Controllers/AuthController.cs:380](../DepiProject/Controllers/AuthController.cs#L380) | `POST /api/Auth/resend-otp` | Public | UNVERIFIED |
| VerifyOtp · [DepiProject/Controllers/AuthController.cs:452](../DepiProject/Controllers/AuthController.cs#L452) | `POST /api/Auth/verify-otp` | Public | UNVERIFIED |
| ResetPassword · [DepiProject/Controllers/AuthController.cs:531](../DepiProject/Controllers/AuthController.cs#L531) | `POST /api/Auth/reset-password` | Public | UNVERIFIED |
| GetDoctorAvailability · [DepiProject/Controllers/AvailabilityController.cs:20](../DepiProject/Controllers/AvailabilityController.cs#L20) | `GET /api/Availability/doctor/{doctorId}` | Public | COMPLETE |
| GetApprovedDoctors · [DepiProject/Controllers/DoctorsController.cs:22](../DepiProject/Controllers/DoctorsController.cs#L22) | `GET /api/Doctors` | Public | COMPLETE |
| GetDoctorById · [DepiProject/Controllers/DoctorsController.cs:46](../DepiProject/Controllers/DoctorsController.cs#L46) | `GET /api/Doctors/{id}` | Public | UNVERIFIED |
| SearchDoctors · [DepiProject/Controllers/DoctorsController.cs:76](../DepiProject/Controllers/DoctorsController.cs#L76) | `GET /api/Doctors/search` | Public | UNVERIFIED |
| GetDoctorsBySpecialization · [DepiProject/Controllers/DoctorsController.cs:106](../DepiProject/Controllers/DoctorsController.cs#L106) | `GET /api/Doctors/by-specialization/{specializationId}` | Public | UNVERIFIED |
| GetDoctorsByCity · [DepiProject/Controllers/DoctorsController.cs:131](../DepiProject/Controllers/DoctorsController.cs#L131) | `GET /api/Doctors/by-city` | Public | UNVERIFIED |
| GetAvailableDoctors · [DepiProject/Controllers/DoctorsController.cs:161](../DepiProject/Controllers/DoctorsController.cs#L161) | `GET /api/Doctors/available` | Public | UNVERIFIED |
| UpdateDoctor · [DepiProject/Controllers/DoctorsController.cs:218](../DepiProject/Controllers/DoctorsController.cs#L218) | `PUT /api/Doctors/{id}` | Manager | UNVERIFIED |
| DeactivateDoctor · [DepiProject/Controllers/DoctorsController.cs:255](../DepiProject/Controllers/DoctorsController.cs#L255) | `PUT /api/Doctors/{id}/deactivate` | Manager | UNVERIFIED |
| GetDoctorVacations · [DepiProject/Controllers/DoctorVacationsController.cs:20](../DepiProject/Controllers/DoctorVacationsController.cs#L20) | `GET /api/DoctorVacations/doctor/{doctorId}` | Public | UNVERIFIED |
| AddDoctorVacation · [DepiProject/Controllers/DoctorVacationsController.cs:45](../DepiProject/Controllers/DoctorVacationsController.cs#L45) | `POST /api/DoctorVacations/doctor/{doctorId}` | Manager | COMPLETE |
| UpdateDoctorVacation · [DepiProject/Controllers/DoctorVacationsController.cs:97](../DepiProject/Controllers/DoctorVacationsController.cs#L97) | `PUT /api/DoctorVacations/{vacationId}` | Manager | UNVERIFIED |
| DeleteDoctorVacation · [DepiProject/Controllers/DoctorVacationsController.cs:140](../DepiProject/Controllers/DoctorVacationsController.cs#L140) | `DELETE /api/DoctorVacations/{vacationId}` | Manager | UNVERIFIED |
| CreateReceptionist · [DepiProject/Controllers/ManagerController.cs:30](../DepiProject/Controllers/ManagerController.cs#L30) | `POST /api/Manager/create-receptionist` | Manager | COMPLETE |
| GetPendingDoctorApplications · [DepiProject/Controllers/ManagerController.cs:113](../DepiProject/Controllers/ManagerController.cs#L113) | `GET /api/Manager/doctor-applications/pending` | Manager | COMPLETE |
| DecideDoctorApplication · [DepiProject/Controllers/ManagerController.cs:137](../DepiProject/Controllers/ManagerController.cs#L137) | `PUT /api/Manager/doctor-applications/{doctorId}/decision` | Manager | COMPLETE |
| GetActiveSpecializations · [DepiProject/Controllers/SpecializationsController.cs:22](../DepiProject/Controllers/SpecializationsController.cs#L22) | `GET /api/Specializations` | Public | UNVERIFIED |
| CreateSpecialization · [DepiProject/Controllers/SpecializationsController.cs:35](../DepiProject/Controllers/SpecializationsController.cs#L35) | `POST /api/Specializations` | Manager | COMPLETE |
| GetSpecializationById · [DepiProject/Controllers/SpecializationsController.cs:64](../DepiProject/Controllers/SpecializationsController.cs#L64) | `GET /api/Specializations/{id}` | Public | UNVERIFIED |
| UpdateSpecialization · [DepiProject/Controllers/SpecializationsController.cs:80](../DepiProject/Controllers/SpecializationsController.cs#L80) | `PUT /api/Specializations/{id}` | Manager | UNVERIFIED |
| DeactivateSpecialization · [DepiProject/Controllers/SpecializationsController.cs:115](../DepiProject/Controllers/SpecializationsController.cs#L115) | `PUT /api/Specializations/{id}/deactivate` | Manager | UNVERIFIED |
| GetDoctorWorkingHours · [DepiProject/Controllers/WorkingHoursController.cs:23](../DepiProject/Controllers/WorkingHoursController.cs#L23) | `GET /api/WorkingHours/doctor/{doctorId}` | Public | UNVERIFIED |
| AddWorkingHour · [DepiProject/Controllers/WorkingHoursController.cs:53](../DepiProject/Controllers/WorkingHoursController.cs#L53) | `POST /api/WorkingHours/doctor/{doctorId}` | Manager | COMPLETE |
| UpdateWorkingHour · [DepiProject/Controllers/WorkingHoursController.cs:112](../DepiProject/Controllers/WorkingHoursController.cs#L112) | `PUT /api/WorkingHours/{workingHourId}` | Manager | UNVERIFIED |
| DeleteWorkingHour · [DepiProject/Controllers/WorkingHoursController.cs:166](../DepiProject/Controllers/WorkingHoursController.cs#L166) | `DELETE /api/WorkingHours/{workingHourId}` | Manager | UNVERIFIED |

## Appendix D. Complete tracked directory inventory

Each heading is a repository-relative directory. Child directories have their own headings. All 245 baseline files are listed, including generated migration metadata and planning artifacts. Git internals, installed dependencies, verification output and this report are excluded.

**`./`**

`.gitignore`, `.prettierignore`, `.prettierrc`, `DepiProject.sln`, `eslint.config.js`, `index.html`, `package-lock.json`, `package.json`, `vite.config.js`

**`DepiProject/`**

`DepiProject.csproj`, `DepiProject.csproj.user`, `DepiProject.http`, `Program.cs`, `appsettings.Development.json`, `appsettings.json`

**`DepiProject/Controllers/`**

`AuthController.cs`, `AvailabilityController.cs`, `DoctorVacationsController.cs`, `DoctorsController.cs`, `ManagerController.cs`, `SpecializationsController.cs`, `WorkingHoursController.cs`

**`DepiProject/DTOs/`**

`AppointmentResponse.cs`, `CreateAppointmentRequest.cs`, `CreateDoctorVacationRequest.cs`, `CreateReceptionistRequest.cs`, `CreateSpecializationRequest.cs`, `CreateWorkingHourRequest.cs`, `DoctorApplicationDecisionRequest.cs`, `DoctorAvailabilityRequest.cs`, `DoctorAvailabilityResponse.cs`, `DoctorListResponse.cs`, `DoctorRegisterDto.cs`, `DoctorVacationResponse.cs`, `PatientRegisterDto.cs`, `UpdateDoctorRequest.cs`, `WorkingHourResponse.cs`

**`DepiProject/DTOs/Auth/`**

`ForgotPasswordRequest.cs`, `LoginRequest.cs`, `ResendOtpRequest.cs`, `ResetPasswordRequest.cs`, `VerifyOtpRequest.cs`

**`DepiProject/Data/`**

`DepiDbContext.cs`

**`DepiProject/Migrations/`**

`20261129164519_InitialClinicDatabase.Designer.cs`, `20261129164519_InitialClinicDatabase.cs`, `20261130001426_passReset.Designer.cs`, `20261130001426_passReset.cs`, `20261130025604_AddDoctorReviewInformation.Designer.cs`, `20261130025604_AddDoctorReviewInformation.cs`, `20261204194938_AddDoctorCity.Designer.cs`, `20261204194938_AddDoctorCity.cs`, `20261204202127_AddWorkingHours.Designer.cs`, `20261204202127_AddWorkingHours.cs`, `20261204204159_AddDoctorVacations.Designer.cs`, `20261204204159_AddDoctorVacations.cs`, `20261204205801_AddAppointments.Designer.cs`, `20261204205801_AddAppointments.cs`, `DepiDbContextModelSnapshot.cs`

**`DepiProject/Model/`**

`Appointment.cs`, `Doctor.cs`, `DoctorVacation.cs`, `Patient.cs`, `Specialization.cs`, `User.cs`, `WorkingHour.cs`

**`DepiProject/Model/Enums/`**

`AppointmentStatus.cs`, `DoctorApprovalStatus.cs`

**`DepiProject/Model/password/`**

`PasswordResetOtp.cs`

**`DepiProject/Properties/`**

`launchSettings.json`

**`DepiProject/Services/`**

`EmailService.cs`, `EmailSettings.cs`, `IEmailService.cs`

**`Documents/`**

`MediCare Literature Review Document.pdf`, `MediCare Project Planning and Management Document.pdf`, `MediCare Requirements Gathering Document.pdf`, `MediCare_System_Analysis_Design.pdf`

**`docs/ui-ux/`**

`design-system.md`, `open-decisions.md`, `requirement-traceability.md`, `run-instructions.md`, `screen-inventory.md`, `user-flows.md`

**`legacy/`**

`index.html`

**`legacy/assets/`**

`app.js`, `styles.css`

**`src/`**

`App.jsx`, `main.jsx`

**`src/app/`**

`DemoContext.js`, `DemoProvider.jsx`, `ThemeContext.jsx`, `ToastContext.js`, `ToastProvider.jsx`, `roles.js`

**`src/components/layout/`**

`AboutDialog.jsx`, `AboutDialog.module.css`, `BottomNav.jsx`, `BottomNav.module.css`, `Brand.jsx`, `Brand.module.css`, `Shell.jsx`, `Shell.module.css`, `Sidebar.jsx`, `Sidebar.module.css`, `ThemeToggle.jsx`, `ThemeToggle.module.css`, `TopBar.jsx`, `TopBar.module.css`, `WorkspaceContent.jsx`, `WorkspaceContent.module.css`, `index.js`, `roleIcons.js`

**`src/components/ui/`**

`Button.jsx`, `Button.module.css`, `Card.jsx`, `Card.module.css`, `EmptyState.jsx`, `EmptyState.module.css`, `FormField.jsx`, `FormField.module.css`, `MetricTile.jsx`, `MetricTile.module.css`, `Skeleton.jsx`, `Skeleton.module.css`, `StatusBadge.jsx`, `StatusBadge.module.css`, `Stepper.jsx`, `Stepper.module.css`, `ToastHost.jsx`, `ToastHost.module.css`, `index.js`

**`src/data/`**

`demo.js`

**`src/features/auth/`**

`AuthArtPanel.jsx`, `AuthArtPanel.module.css`, `AuthScreen.jsx`, `AuthScreen.module.css`, `ProfileCompletionDialog.jsx`

**`src/features/doctor/`**

`ClinicalDocuments.jsx`, `ClinicalDocuments.module.css`, `ClinicalNoteEditor.jsx`, `ClinicalNoteEditor.module.css`, `ClinicalWorkspace.jsx`, `ClinicalWorkspace.module.css`, `Consultations.jsx`, `Consultations.module.css`, `DoctorFollowup.jsx`, `DoctorFollowup.module.css`, `DoctorSchedule.jsx`, `DoctorSchedule.module.css`, `PrescriptionEditor.jsx`, `PrescriptionEditor.module.css`

**`src/features/landing/`**

`BookingPreview.jsx`, `BookingPreview.module.css`, `DoctorSummary.jsx`, `DoctorSummary.module.css`, `HeroSection.jsx`, `HeroSection.module.css`, `LandingHeader.jsx`, `LandingHeader.module.css`, `LandingScreen.jsx`, `LandingScreen.module.css`, `RoleTiles.jsx`, `RoleTiles.module.css`

**`src/features/manager/`**

`ManagerFinance.jsx`, `ManagerFinance.module.css`, `ManagerOverview.jsx`, `ManagerOverview.module.css`, `ManagerReports.jsx`, `ManagerReports.module.css`, `ManagerSchedule.jsx`, `ManagerSchedule.module.css`, `ManagerSettings.jsx`, `ManagerSettings.module.css`, `ManagerStaffAdmin.jsx`, `ManagerStaffAdmin.module.css`

**`src/features/patient/`**

`AppointmentActionDialog.jsx`, `AppointmentActionDialog.module.css`, `BookingDialog.jsx`, `BookingDialog.module.css`, `BookingDialogActions.jsx`, `BookingStepDetails.jsx`, `BookingStepDetails.module.css`, `BookingStepDoctor.jsx`, `BookingStepDoctor.module.css`, `BookingStepReview.jsx`, `BookingStepReview.module.css`, `DoctorCard.jsx`, `DoctorCard.module.css`, `DoctorDirectory.jsx`, `DoctorDirectory.module.css`, `PatientAppointments.jsx`, `PatientAppointments.module.css`, `PatientHome.jsx`, `PatientHome.module.css`, `PatientInbox.jsx`, `PatientInbox.module.css`, `PatientProfile.jsx`, `PatientProfile.module.css`, `PatientRecords.jsx`, `PatientRecords.module.css`, `PrescriptionPrintDialog.jsx`, `PrescriptionPrintDialog.module.css`

**`src/features/reception/`**

`AttendanceDialog.jsx`, `CheckInDialog.jsx`, `CheckInDialog.module.css`, `CollectionDialog.jsx`, `CollectionDialog.module.css`, `ContactWork.jsx`, `ContactWork.module.css`, `FinanceTotals.jsx`, `FinanceTotals.module.css`, `OperationalAppointmentList.jsx`, `OperationalAppointmentList.module.css`, `OperationalAppointmentRow.jsx`, `OperationalAppointmentRow.module.css`, `ReceptionAppointments.jsx`, `ReceptionAppointments.module.css`, `ReceptionCollections.jsx`, `ReceptionCollections.module.css`, `ReceptionDesk.jsx`, `ReceptionDesk.module.css`, `ReceptionRegistration.jsx`, `ReceptionRegistration.module.css`, `ReceptionWaiting.jsx`, `ReceptionWaiting.module.css`, `StaffCancellationDialog.jsx`, `StaffCancellationDialog.module.css`

**`src/hooks/`**

`index.js`, `useBookingFlow.js`, `useToast.js`

**`src/logic/`**

`booking.js`, `booking.test.js`, `cancellation.js`, `cancellation.test.js`, `clinical.js`, `clinical.test.js`, `constants.js`, `finance.js`, `finance.test.js`, `operational.js`, `operational.test.js`, `reschedule.js`

**`src/styles/`**

`bootstrap-overrides.css`, `motion.css`, `print.css`, `tokens.css`


## Appendix E. Resolved NuGet dependency closure

The restore produced the following package versions for the API. This includes transitive libraries. Package presence alone does not establish that a corresponding integration is configured.

| Package | Version |
|---|---|
| Azure.Core | 1.41.0 |
| Azure.Identity | 1.12.1 |
| Humanizer.Core | 2.14.1 |
| Microsoft.AspNetCore.Authentication.JwtBearer | 8.0.34 |
| Microsoft.AspNetCore.Cryptography.Internal | 8.0.34 |
| Microsoft.AspNetCore.Cryptography.KeyDerivation | 8.0.34 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 8.0.34 |
| Microsoft.Bcl.AsyncInterfaces | 6.0.0 |
| Microsoft.CodeAnalysis.Analyzers | 3.3.3 |
| Microsoft.CodeAnalysis.Common | 4.5.0 |
| Microsoft.CodeAnalysis.CSharp.Workspaces | 4.5.0 |
| Microsoft.CodeAnalysis.CSharp | 4.5.0 |
| Microsoft.CodeAnalysis.Workspaces.Common | 4.5.0 |
| Microsoft.Data.SqlClient.SNI.runtime | 5.1.2 |
| Microsoft.Data.SqlClient | 5.1.9 |
| Microsoft.EntityFrameworkCore.Abstractions | 8.0.34 |
| Microsoft.EntityFrameworkCore.Analyzers | 8.0.34 |
| Microsoft.EntityFrameworkCore.Design | 8.0.34 |
| Microsoft.EntityFrameworkCore.Relational | 8.0.34 |
| Microsoft.EntityFrameworkCore.SqlServer | 8.0.34 |
| Microsoft.EntityFrameworkCore.Tools | 8.0.34 |
| Microsoft.EntityFrameworkCore | 8.0.34 |
| Microsoft.Extensions.ApiDescription.Server | 6.0.5 |
| Microsoft.Extensions.Caching.Abstractions | 8.0.0 |
| Microsoft.Extensions.Caching.Memory | 8.0.1 |
| Microsoft.Extensions.Configuration.Abstractions | 8.0.0 |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 |
| Microsoft.Extensions.DependencyInjection | 8.0.1 |
| Microsoft.Extensions.DependencyModel | 8.0.2 |
| Microsoft.Extensions.Identity.Core | 8.0.34 |
| Microsoft.Extensions.Identity.Stores | 8.0.34 |
| Microsoft.Extensions.Logging.Abstractions | 8.0.2 |
| Microsoft.Extensions.Logging | 8.0.1 |
| Microsoft.Extensions.Options | 8.0.2 |
| Microsoft.Extensions.Primitives | 8.0.0 |
| Microsoft.Identity.Client.Extensions.Msal | 4.65.0 |
| Microsoft.Identity.Client | 4.76.0 |
| Microsoft.IdentityModel.Abstractions | 7.7.3 |
| Microsoft.IdentityModel.JsonWebTokens | 7.7.3 |
| Microsoft.IdentityModel.Logging | 7.7.3 |
| Microsoft.IdentityModel.Protocols.OpenIdConnect | 7.7.3 |
| Microsoft.IdentityModel.Protocols | 7.7.3 |
| Microsoft.IdentityModel.Tokens | 7.7.3 |
| Microsoft.OpenApi | 1.6.14 |
| Microsoft.SqlServer.Server | 1.0.0 |
| Microsoft.Win32.SystemEvents | 6.0.0 |
| Mono.TextTemplating | 2.2.1 |
| Swashbuckle.AspNetCore.Swagger | 6.6.2 |
| Swashbuckle.AspNetCore.SwaggerGen | 6.6.2 |
| Swashbuckle.AspNetCore.SwaggerUI | 6.6.2 |
| Swashbuckle.AspNetCore | 6.6.2 |
| System.ClientModel | 1.0.0 |
| System.CodeDom | 4.4.0 |
| System.Collections.Immutable | 6.0.0 |
| System.Composition.AttributedModel | 6.0.0 |
| System.Composition.Convention | 6.0.0 |
| System.Composition.Hosting | 6.0.0 |
| System.Composition.Runtime | 6.0.0 |
| System.Composition.TypedParts | 6.0.0 |
| System.Composition | 6.0.0 |
| System.Configuration.ConfigurationManager | 6.0.1 |
| System.Diagnostics.DiagnosticSource | 6.0.1 |
| System.Drawing.Common | 6.0.0 |
| System.Formats.Asn1 | 8.0.2 |
| System.IdentityModel.Tokens.Jwt | 7.7.3 |
| System.IO.Pipelines | 6.0.3 |
| System.Memory.Data | 1.0.2 |
| System.Memory | 4.5.4 |
| System.Numerics.Vectors | 4.5.0 |
| System.Reflection.Metadata | 6.0.1 |
| System.Runtime.Caching | 6.0.0 |
| System.Runtime.CompilerServices.Unsafe | 6.0.0 |
| System.Security.AccessControl | 6.0.0 |
| System.Security.Cryptography.ProtectedData | 6.0.0 |
| System.Security.Permissions | 6.0.0 |
| System.Security.Principal.Windows | 5.0.0 |
| System.Text.Encoding.CodePages | 6.0.0 |
| System.Text.Encodings.Web | 4.7.2 |
| System.Text.Json | 4.7.2 |
| System.Threading.Channels | 6.0.0 |
| System.Threading.Tasks.Extensions | 4.5.4 |
| System.Windows.Extensions | 6.0.0 |
