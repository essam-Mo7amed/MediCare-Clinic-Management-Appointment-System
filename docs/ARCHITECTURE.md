# Incremental architecture extraction

**Present.** DepiProject is the Web SDK host for controllers, DTOs, Identity configuration, JWT and SMTP. It references MediCare.Data, a net10.0 class library owning the entities, enums, Identity User, DepiDbContext, seven historical migration pairs and snapshot. Web and Data both reference MediCare.Services. Services has no package or project references. MediCare.IntegrationTests references the host. The React presentation uses AuthProvider and the clinic API. The fixture provider is outside the mounted route tree. All six DoctorsController GET actions use the directory service. Its two manager PUT actions and the Specializations, WorkingHours, DoctorVacations and Availability controllers still access DepiDbContext directly. Manager takes the context, UserManager and RoleManager. Auth takes the context, UserManager, IEmailService and configuration. Program composes scoped EF/Identity stores and email, JWT validation and startup seeding. Preserve current routes, response shapes, authorizations and transaction boundaries as each use case moves. See the [action catalogue](CURRENT_STATE_AUDIT.md#appendix-c-action-by-action-api-inventory).

**Target references.** DepiProject (existing host) → MediCare.Services and MediCare.Data for composition. MediCare.Data → MediCare.Services for repository, unit-of-work and integration contracts. Services has no reference to Data, Web, MVC or EF stores. Keep application commands, result models, rules and factories in Services, persistence models/queries and adapters in Data, request binding, IActionResult mapping and JWT middleware in Web. Avoid exposing DbSet/IQueryable through contracts. Build each project for the agreed host TFM. Physical layers share one process and database.

1. **ARC-01, establish the regression fixture.** Add a backend integration test project referencing the existing host, using WebApplicationFactory with synthetic JWT/OTP/manager settings and a unique SQL Server database per test run. Provision/migrate it before host bootstrap. Capture seven IDs, schema and prior-audit request outcomes. Add a unit project when the first pure rule is extracted. CI should identify its own disposable SQL database explicitly and isolate concurrent contexts. No shared DB cleanup or production credentials.
2. **ARC-02, move EF intact.** Create MediCare.Data, move Model (including enums and PasswordResetOtp), DepiDbContext, all migration classes/designers and the snapshot together. Initially retain their existing DepiProject.Model, DepiProject.Data and DepiProject.Migrations namespaces so generated attributes, snapshot entity names and consumers still resolve. Keep historical files and IDs byte-identical. Keep IdentityUser subclass/User and IdentityDbContext<User> together. Move provider and Identity.EF dependencies with the context. Web retains JWT, Swagger and startup composition. Keep EF tooling available to the startup project for CLI use.
3. **Migration discovery.** Register UseSqlServer with MigrationsAssembly(typeof(DepiDbContext).Assembly.GetName().Name) or verify same-assembly default explicitly. Keep the __EFMigrationsHistory table and the existing connection unchanged for upgrades. Run targeted EF commands with --project MediCare.Data --startup-project DepiProject --context DepiDbContext using tooling matching the actual EF major. Check GetMigrations(), GetAppliedMigrations() and pending model changes on a disposable database. Compare SQL schema plus full migration history for a fresh DB and a DB initialized with the pre-extraction assembly. An already-migrated clone must see zero reapplications and preserve a synthetic existing record. Do not scaffold a new Initial migration. Investigate any EF 8→10 snapshot discrepancy before approving the runtime upgrade.
4. **ARC-03, extract a narrow read path.** Define directory query/response contracts in MediCare.Services, implement the SQL projection in Data, inject a scoped service in DoctorsController. Preserve public JSON and filters. Move remaining schedule/use-case methods incrementally behind scoped contracts. Use MediCare.Services.* and MediCare.Data.* namespaces for new code. Avoid blanket renaming of model types embedded in the snapshot.
5. **Identity and stateful writes.** Keep AddIdentity<User,IdentityRole>().AddEntityFrameworkStores<DepiDbContext>(), default token providers and bearer configuration in the host composition root. Introduce Services ports for required account/role and token/email operations. Implement EF/Identity adapter in Data; implement configuration-based JWT issuance and SMTP adapters at composition boundary. Register scoped repositories and unit of work against the single request-scoped context, so Identity writes and profile writes share an explicit transaction. No repository creates a second context or commits independently. Bootstrap runs within explicit scopes. Port patient enrollment, doctor application/approval, receptionist provisioning and reset individually with rollback and role regression tests. Keep public DTOs in host until mapped. Replace domain status string comparisons only under parity tests.
6. **First transactional slice.** Booking service invokes explicit AppointmentFactory for consultation/eligible follow-up. Unit of work protects re-read, conflicts, duplicate keys, reservation, terms and outbox write until commit. Decide exact SQL concurrency guard separately (DEC-04 plus discovery D-03). Worker later uses notification channel factory. Unit tests cover factories/eligibility; SQL Server race tests use independent transactions and verify final rows. Frontend calls the narrow API through real role flows, preserving existing component design.

### Seven historical IDs in order

```text
20261129164519_InitialClinicDatabase
20261130001426_passReset
20261130025604_AddDoctorReviewInformation
20261204194938_AddDoctorCity
20261204202127_AddWorkingHours
20261204204159_AddDoctorVacations
20261204205801_AddAppointments
```

At each extraction step run backend build and the SQL-backed fixture, then frontend checks if presentation changes. Require audit parity for registration/login/approval, public doctor list, patient denial on manager route, working-hour slots and vacation suppression. Capture current behavior and separately track intentional security fixes. New schema for new features requires additive reviewed migrations after parity. ARC-02 completed the physical Data move. ARC-03 completed the doctor directory read path.

### EF tooling after ARC-02

With a dedicated local database configured through ConnectionStrings__DefaultConnection and synthetic host settings, run the following from the solution root using dotnet-ef 10.0.15.

```powershell
dotnet ef migrations list --project MediCare.Data --startup-project DepiProject --context DepiDbContext
dotnet ef migrations has-pending-model-changes --project MediCare.Data --startup-project DepiProject --context DepiDbContext
```

EF discovers migrations in the context assembly by default. Both now reside in MediCare.Data.dll and retain their DepiProject namespaces. The Web host retains EF Tools for design-time startup; Data owns EF Core, SqlServer and Identity.EntityFrameworkCore. All four packages are 10.0.15. JWT Bearer 10.0.15 and Swashbuckle 6.6.2 remain in Web.

### ARC-03 directory and transaction boundaries

DoctorsController binds HTTP input and maps results. DoctorDirectoryService trims search terms and validates available-doctor intervals against local time. DoctorRepository applies the active doctor/user/specialization and approval predicates before projecting the seven existing response properties in SQL. The available-doctors query includes covering hours and excludes whole-day vacations and overlapping non-cancelled appointments. AvailabilityController's separate slot algorithm continues to block only pending and confirmed appointments.

Services owns the filter, read DTO and interfaces. IReadRepository<TFilter,TItem> supports asynchronous filtered lists; its EF base materializes the provider query with the caller's cancellation token. IDoctorRepository adds lookup and available-doctor queries. This gives the directory a common read operation without moving EF entities into Services or adding a shared-domain project. Only Data builds IQueryable expressions. Web composes the scoped directory service, doctor repository, Unit of Work and existing DbContext. The system clock is a singleton.

IUnitOfWork.SaveChangesAsync flushes tracked writes. ExecuteInTransactionAsync commits on successful callback completion and rolls back an uncommitted transaction on disposal after failure. The caller must save the intended changes within the callback. A failure also clears tracked state in that scope. Repositories have no commit operation. Current directory reads need no explicit transaction. The relational test coordinates the scoped EF context, unit of work and repository; future booking concurrency and isolation choices remain open.

### SEC-01 authentication and recovery

Web owns authentication middleware, rate limits, Identity composition, session validation, email delivery and opt-in Manager provisioning. Services owns the recovery and delivery contracts, credential hashing and time/attempt limits. The Data adapter coordinates Identity and SQL Server. Each recovery transition takes an update lock on the relevant Identity user in the same SQL transaction as its state change. OTP verification stores only the digest of the Identity reset proof in the consumed OTP hash column. Reset checks that digest and the request expiry, lets Identity validate the proof and update the password/security stamp, and invalidates outstanding recovery rows before commit. A failed password policy check leaves the proof usable until expiry. No security schema change was required.

Every authenticated bearer request checks current account activity, security-stamp version, role membership and applicable doctor/patient eligibility against SQL. The signed token contains a digest of the security stamp. This adds a database read and makes authenticated requests depend on database availability. It rejects old tokens after password reset, doctor deactivation, or a current privilege mismatch. Deploy all API instances together and require fresh login after rollout. Identity Data Protection keys must be persisted and shared by cooperating instances.

#### Contracts for UI-01

| Route | Client behavior |
|---|---|
| POST /api/Auth/login | Success payload is unchanged. Handle 401 for invalid credentials, 403 for ineligible accounts and 429 for a temporary limit. Five failed attempts trigger a five-minute Identity lockout. |
| POST /api/Auth/forgot-password | Valid email input receives 200 with message, requestId and expiresInMinutes for eligible, unknown and suppressed requests. Present the same acknowledgement. Retain the original handle and use resend for retries; starting over during cooldown can return a decoy handle. |
| POST /api/Auth/resend-otp | Send the original requestId. The same generic acknowledgement echoes it. A live unverified request can receive another code after 60 seconds. First sends and resends together allow three deliveries per account in 15 minutes. |
| POST /api/Auth/verify-otp | Send requestId and six-digit otp. A code is valid for five minutes and permits five guesses. Success returns requestId, resetProof, resetTokenExpiresInMinutes (10) and message. Invalid, expired and consumed codes return 400. |
| POST /api/Auth/reset-password | Send requestId, resetProof, newPassword and confirmPassword. Keep the proof in memory, out of URLs and logs. Success returns 200 and requires a fresh login. Invalid proof or password returns 400. The server sends no-store on auth actions. |
| Public doctor and vacation reads | Directory rows contain doctorId, displayName, specializationName, city and profileImageKey. Vacation GET contains doctorVacationId, doctorId, startDate and endDate. Authorized Manager write responses retain the internal vacation reason. |

A process-local, per-remote-IP fixed window allows 40 login requests or 30 recovery requests per minute. The recovery endpoints share a bucket and return 429 when exhausted. SQL-backed delivery quotas apply across application instances. Network topology and trusted proxy configuration matter when deploying the per-IP limiter. SMTP is attempted after commit; a delivery failure logs a generic warning and returns the same acknowledgement. Delivery latency can still differ for registered accounts. Operators should monitor failures and use a controlled recipient for delivery checks.

### UI-01 frontend integration

The React hash routes are /, /access, /directory and /workspace/:roleId/:pageId. The landing preview, public directory and patient directory use the public doctor APIs. The manager overview and settings page both show the real pending-application queue. Other role pages identify the signed-in workspace and display an unavailable state where the backing feature is unfinished. The fixture provider, clinical screens, booking dialog, reception, finance, notification and reporting prototypes are outside the mounted application. No appointment is submitted by selecting a date or viewing a slot.

AuthProvider keeps the JWT and identity in React memory. The access screen uses the existing Auth endpoints for register-patient, apply-doctor, login, forgot-password, resend-otp, verify-otp and reset-password. Registration requires a separate sign-in. Sign-in chooses a workspace from the returned role memberships. A token expiry timer or a 401 for the current bearer clears the session. A 403 preserves the session and displays the refusal. Refreshing or closing the tab clears the session and any recovery proof. SQL-backed authorization remains at the API. Public-only reads do not check for server-side session revocation.

The directory uses GET /api/Specializations, /api/Doctors, /api/Doctors/{id}, /api/Doctors/search?name=, /api/Doctors/by-city?city= and /api/Doctors/by-specialization/{id}. Combined searches intersect the returned doctor IDs. The backend currently exposes separate filters. Requests are cancellable and superseded results are discarded. The detail view requests /api/Availability/doctor/{id}?date=YYYY-MM-DD&slotDurationMinutes=30. Times are displayed as supplied by the clinic API. Fees and consultation types have no public API values. The date-specific slot endpoint blocks pending and confirmed appointments; the separate range-search endpoint also blocks completed appointments and has stricter doctor visibility predicates. SCH-01 owns reconciliation and clinic-timezone rules.

Manager reviews use authenticated GET /api/Manager/doctor-applications/pending and PUT /api/Manager/doctor-applications/{doctorId}/decision. The queue reloads after a successful decision. Rejection requires a reason.

#### Running the integrated frontend locally

1. Configure the private development settings and dedicated migrated SQL catalog described in [project baseline](PROJECT_BASELINE.md#private-development-configuration). For recovery tests use a local mail sink. Supply missing specialty and working-hour fixture data through existing authorized APIs.
2. Start the API from the repository root with `dotnet run --project DepiProject --launch-profile http`. This profile uses http://localhost:5001. Use `npm ci` for a clean frontend installation, then `npm run dev` in a second terminal.
3. Open the Vite URL and use My account for registration or sign-in. The development server proxies /api to the API host. To use a different private development port set MEDICARE_API_TARGET in the Vite process environment before starting it.
4. In production serve the frontend and /api under the same HTTPS origin. VITE_API_BASE_URL optionally replaces the public /api prefix at build time. Vite-exposed values are public. Cross-origin deployments require their own reviewed origin policy.
