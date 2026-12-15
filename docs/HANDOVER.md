# MediCare Multi-Agent Handover

## MonsterASP.NET release

The active release targets MonsterASP.NET. Use [the hosting guide](MONSTERASP.md) and the four files from the matching GitHub artifact. The site ZIP excludes local credentials and the manual test guide. The test cases remain in docs. Earlier Azure and review-route notes are historical. Deployment needs a hosted website, MSSQL database and private settings.

## Arabic workflow release

The approved review UI is included in this release. See [Demo clinic](DEMO_CLINIC.md) for isolated Arabic data and deployment prerequisites. The language toggle mirrors the interface and covers navigation, booking, the test guide and key workspace screens. Some detailed tools and backend messages remain English. Keep private settings outside Git. Azure deployment remains manual.

## Workflow review, 14 December 2026

The original worktree is on main at 4f4b387. Review branch `fix/workflow-audit-20261214` adds one retry for an isolated booking ownership read selected as a SQL deadlock victim and checks prescription print access. It removes the tracked clinical upload from the index. The original blob remains in repository history. Its contents were not inspected. See [verification evidence](PROGRESS.md#workflow-review-14-december-2026).

## Gemini demo (16 December 2026)

Restart the UI branch API in Development. For T38 ask "How do I reschedule my appointment?" and look for the Gemini badge. Doctor listings and personal lookups stay local. GeminiDemo:Enabled and GeminiDemo:ApiKey live in .NET User Secrets. Rotate the shared key in Google AI Studio and replace locally. Disable the flag to revert to the existing provider configuration. Only use this with synthetic data in an educational demo. No clinical use.

## Assistant review (16 December 2026)

Use T36 with an approved test mailbox and T38 with the API restarted on the UI branch. Development loads SMTP and OTP settings from shared .NET user secrets. Keep credentials out of appsettings files and Git. A successful recovery request alone does not prove delivery because the response is uniform. The chatbot uses local role guides and appointment lookups. The optional external provider receives prepared public clinic guidance, never raw messages. Leave it disabled during local tests.

## Manual UI review · 14 December 2026

Branch `ui/manual-workflow-review` starts at main 4f4b387. Open `/#/review` or [the manual walkthrough](MANUAL_TESTING.md). Start with T01 for an empty clinic or T11 for a clinic with accounts and published hours. Use a separate tab per role. The downloadable report includes test IDs and spaces for actual results and requested changes. A temporary local preview uses a separate disposable database. Credentials and test mail stay outside the repository.

## Latest verified state · FINAL-01 MVP Integration Audit (11 December 2026)

- **Branch & HEAD:** `development` at `bf5dc00` (working tree includes full audited MVP across Phases 1–4 + FINAL-01 integration fixes)
- **Preserved checkpoints:** `refs/checkpoints/bkg01-01f3fccb77`, `refs/checkpoints/bkg02-8ab7834757`, `refs/checkpoints/ops01-48689b8695`, `refs/checkpoints/ops02-mvp`, `refs/checkpoints/pre-cln-mvp`, `refs/checkpoints/cln-mvp` (`d21794d1ff324d5eae67d2d6a23631c002c64e65`), `refs/checkpoints/fin-adm-mvp`, `refs/checkpoints/msg-ai-mvp`, and **`refs/checkpoints/final-integration`** (latest verified tree; see `git rev-parse refs/checkpoints/final-integration`)
- **Active / completed milestone:** `FINAL-01` — MVP Integration Audit & Completion (**Verified & Complete**). Ready for **owner manual acceptance testing** (see [MANUAL_ACCEPTANCE_GUIDE.md](MANUAL_ACCEPTANCE_GUIDE.md)) and subsequent **focused P2/P3 UI refinement / `REL-01`**.
- **FINAL-01 audit fixes:**
  1. `AssistantContracts.cs`: isolated caller-specific `ownUpcomingSummary` inside `LocalClinicData` so external AI providers receive only non-personal directory/policy metadata.
  2. `AccountProfile.jsx`, `Shell.jsx`, `roles.js`: replaced Patient `profile` / `access` placeholder text with live `AccountProfile` metrics (`/appointments/mine`, `/finance/mine`, `/clinical/patients/me/records`, unread count), case-insensitive `'patient'` role matching, and consolidated redundant `access` link.
  3. Added disabled-adapter zero-HTTP checks & SignalR disabled-account revocation (`SessionValidation` HTTP + WebSocket 401) in `NotificationAndAssistantTests.cs`.
- **Current migration:** `20261211113824_NotificationsAndDelivery` (15 total EF Core migrations; zero pending model changes).
- **Latest verification:** Release build `0` warnings/`0` errors; **134 automated tests passing** (`59` SQL integration + `35` backend unit + `40` frontend Vitest); ESLint & Vite production build (`2,044` modules) clean; EF model drift clean; Chrome Browser-to-SQL acceptance (`AccountProfile`, live SignalR, `SafetyGuard`, cross-patient `404`) passed; `MediCare_ManualDev` untouched.
- **External service limitation:** SendGrid, Twilio, and OpenAI adapters default to disabled (`Skipped` / `FaqFallback`) without User Secrets; contract-verified against fake HTTP handlers only. See [MANUAL_ACCEPTANCE_GUIDE.md](MANUAL_ACCEPTANCE_GUIDE.md#6-external-provider-readiness--live-smoke-configuration) for live smoke keys.
- **Next agent instructions:** Read `AGENTS.md`, this file, and `UI_BACKLOG.md`. Protect `MediCare_ManualDev`. Do NOT begin `REL-01` UI redesign, Azure deployment, or CI/CD without explicit project-owner authorization.

## Previous verified state · MSG-01 + AI-01 MVP (11 December 2026)

## Previous verified state · FIN-01 + ADM-01 MVP (11 December 2026)

## CLN-01 / CLN-02 academic MVP · 11 December 2026

The owner approved selective integration of Ahmed-Hegazy101’s clinical module. Start with the clinical entry at the end of PROGRESS for verification, checkpoint refs and scope. The older OPS handovers below describe earlier checkpoints.

**Swagger route-conflict fix verified:** Replaced the conflicting `DeskController.Attendance` / `DeskController.Consult` `{actionName}` regex routes in `DepiProject/Controllers/DeskController.cs` with five explicit routes (`check-in`, `no-show`, `arrived-not-seen`, `start`, `complete`), preserving all public `/api/desk/visits/{reference}/*` URLs, role checks, validation, locking and versioning. Verified after the fix: Release build (0 warnings, 0 errors), focused `DeskOperationsTests` (6/6 including `SwaggerGeneratesDocumentAndUiWithAllDeskRoutes`), full backend suite (53 SQL integration + 16 unit tests), live Development `GET /swagger/v1/swagger.json` and `GET /swagger/index.html` (HTTP 200), and `MediCare_ManualDev` untouched. Preserved local checkpoint: `refs/checkpoints/cln-mvp`.

1. Reception registers or selects the patient, books and checks in the visit. In Doctor → Consultations, start the assigned visit and choose **Open clinical record**.
2. Record symptoms, diagnosis, treatment plan, internal notes, allergy status and medical history. Set a follow-up deadline if appropriate. Save the draft, prepare medications and upload any private attachment.
3. Complete the visit through the existing desk action. Finalize and release the record, then release any finalized prescription and selected attachments. A replacement prescription becomes current only when the doctor releases it.
4. A linked patient uses **My records** for released content, version-labeled printing and authenticated downloads. Clinic-only patients have no portal login. Reception and management use operational screens.
5. Follow-up booking uses the normal directory, type, slot and consent flow. A released recommendation must cover the patient, doctor and selected instant. See BUSINESS_RULES for cancellation and rescheduling.
6. For storage recovery use the offline SQL inventory and quarantine procedure in ARCHITECTURE. Keep each environment’s clinical storage private and separate. Production scanning, retention, coordinated backups and the outstanding academic decisions remain open.

Preserve the actual development working tree and existing checkpoint refs. FIN-01 and ADM-01 require fresh owner authorization.

## Previous handover · OPS-02 MVP

The owner authorized Phase 1 of the revised academic MVP roadmap. The OPS-01 handover below is historical and accepted. Owner manual verification covered cancellation, rescheduling, history and staff appointment lists. OPS-01 personal testing began and the full developer walkthrough is deferred. The Manager can provision a Receptionist in authorized Swagger while UI-FIX-01 awaits final integration.

OPS-02 keeps all eleven migrations. Reception registration, clinic-day reads and attendance transitions use separate application services and persistence adapters. DeskController preserves the existing routes and maps HTTP action names to typed attendance actions. The React clinic screens are split by workflow. See the latest PROGRESS entry for verification and continuation status.

### Manual clinic journey

1. As Manager, use the authorized Swagger endpoint `POST /api/Manager/create-receptionist` if a test Receptionist is needed.
2. As Receptionist, open **Register & book**, find the patient or create a clinic-only profile, select the doctor and interval, review the terms with the patient and confirm agreement. Use an existing linked patient to demonstrate the patient's history afterward.
3. On the clinic-local appointment day, open **Check-in desk** and check in the visit. **Waiting list** shows scheduled order, arrival and elapsed waiting time as of the last refresh.
4. As the assigned Doctor, open **Consultations**. Use **Waiting only** to find the patient, then clear it to see the active consultation after starting. Complete the visit explicitly.
5. As the linked Patient, choose **Appointments → History and cancelled → View details**. A clinic-only profile has no portal credentials. Manager can inspect the daily desk or waiting list.

Existing legacy appointments without a booking receipt remain visible in the historical appointment lists. Operational writes require a reference, authoritative interval and version. Staff must review legacy rows individually.

## Historical OPS-01 repository & checkpoint state

- **Branch:** `development`
- **Git HEAD:** `627f425` (`feat: add appointment and leave operations workflows`)
- **Uncommitted working tree edits (after `627f425`):** `AGENTS.md`, `docs/PROGRESS.md`, `docs/TRACEABILITY.md`, `docs/IMPLEMENTATION_PLAN.md`, `docs/HANDOVER.md`, `tests/MediCare.IntegrationTests/LeaveOperationsTests.cs`
- **Preserved checkpoints:** `refs/checkpoints/bkg01-01f3fccb77`, `refs/checkpoints/bkg02-8ab7834757`
- **Latest OPS-01 checkpoint:** `refs/checkpoints/ops01-48689b8695` (created over verified OPS-01 working tree; see `git for-each-ref refs/checkpoints/`)
- **Current migration:** `20261209221833_DoctorLeaveImpact` (11 total EF Core migrations; zero pending model changes)

## Active Milestone & Status

- **Completed milestones:** `OPS-01` — Doctor Leave and Schedule Impact Management; `OPS-02` — Reception registration/booking and attendance (**Verified & Complete**)
- **Next milestone:** `CLN-01` — Clinical records and prescriptions (**Not started; requires explicit project-owner authorization**)

## Completed Implementation (`OPS-01`)

- **Backend:** `DepiProject/Controllers/LeaveController.cs`, `DepiProject/Controllers/ContactTasksController.cs`, `MediCare.Services/Operations/LeaveService.cs`, `MediCare.Services/Operations/ContactService.cs`, `MediCare.Data/Operations/LeaveModel.cs`, `MediCare.Data/Operations/LeaveStore.cs`, `MediCare.Data/Operations/ContactStore.cs`, `MediCare.Data/Scheduling/ScheduleRepository.cs` (approved leave intervals block availability), `MediCare.Services/Booking/BookingService.cs` (`CreateLocked` boundary), `MediCare.Data/Migrations/20261209221833_DoctorLeaveImpact.cs`.
- **Frontend:** `src/features/doctor/LeaveRequests.jsx`, `src/features/reception/ContactWork.jsx`, `src/features/patient/AppointmentWorkspace.jsx` (`ClinicCancelled` history & `/api/contact-tasks/related/{reference}` links), `src/components/layout/Shell.jsx`.
- **Tests:** `tests/MediCare.IntegrationTests/LeaveImpactTests.cs`, `tests/MediCare.IntegrationTests/LeaveOperationsTests.cs` (including `IClassFixture<ClinicFixture>` isolation and additional privacy, history, related-link, pending-availability and role/self-approval transition checks).

## Remaining Work

- None for `OPS-01`.
- Future milestones (`CLN-01`, `CLN-02`, `MSG-01`, `FIN-01`, `ADM-01`, `AI-01`, `REL-01`) remain unimplemented and must not start without project-owner authorization.

## Latest Verification Results (10 December 2026)

- **Backend Release build:** `0` warnings, `0` errors.
- **Automated tests:** `101` passed (`45` SQL integration + `16` backend unit + `40` frontend Vitest across 8 files), `0` failed, `0` skipped.
- **Frontend lint & production build:** `eslint .` clean; `vite build` succeeded (`1,994` modules).
- **Database:** Fresh 11-migration install, schema/constraints/indexes check, and populated 10→11 upgrade parity passed (`dotnet-ef` 10.0.15). `MediCare_ManualDev` untouched.
- **Browser-to-SQL acceptance:** All 15 `OPS-01` steps passed via Headless Chrome → `dist/` → Release Kestrel → disposable LocalDB.

## Known Defects, Blockers & Unresolved Academic Decisions

- **No open OPS-01 defects or blockers.** Note: `dotnet test` and `sqllocaldb`/`dotnet-ef` on LocalDB require running outside restricted sandboxes on Windows because `vstest.console` loopback sockets and LocalDB HKCU user-instance registry access are blocked inside the sandbox.
- **Unresolved academic/release decisions (preserve):**
  - `DEC-04`: Immediate `Confirmed` booking state is provisional pending instructor disposition vs doctor acceptance.
  - `DEC-01`: Academic acceptance of React/Vite replacing traditional MVC views.
  - `DEC-03` / `DEC-05` / `DEC-07` / `DEC-08` / `DEC-09`: Role mapping reconciliation, clinic operating policy confirmation, external rotation of historical credentials, notification/AI external accounts, and final performance/UAT targets.

## Exact Verification Commands

```powershell
# Backend Release build
dotnet build DepiProject.sln -c Release --no-restore -m:1

# Backend unit + SQL Server LocalDB integration suite (run with LocalDB/loopback access)
dotnet test DepiProject.sln -c Release --no-build -m:1

# Frontend lint, Vitest, and production bundle
npm run lint; npm test; npm run build

# EF Core migration check (point ONLY to a disposable LocalDB database with ASPNETCORE_ENVIRONMENT=Testing)
& "$env:LOCALAPPDATA\MediCare\ef-10.0.15\dotnet-ef.exe" migrations has-pending-model-changes --project MediCare.Data --startup-project DepiProject --context DepiDbContext --no-build --configuration Release
```

## Instructions for Next Implementation Agent

1. Read `AGENTS.md` and this `docs/HANDOVER.md` first.
2. Verify `git branch`, `git status`, and `git for-each-ref refs/checkpoints/` before making edits.
3. Wait for explicit project-owner authorization before starting `CLN-01` or another future milestone.
4. Never migrate, seed, reset, or test against `MediCare_ManualDev`; use disposable LocalDB catalogs and synthetic identities only.
5. Update `docs/PROGRESS.md`, `docs/TRACEABILITY.md`, and `docs/HANDOVER.md` before ending any session, and record actual quota/usage only if reliably exposed by the environment.

## Latest verified checkpoint · OPS-02 MVP

OPS-02 is complete and verified. See PROGRESS for commands, receipt references and migration parity. Release build was clean, 106 tests passed (50 SQL + 16 backend unit + 40 frontend), frontend lint/build passed and the final 12-step browser-to-SQL acceptance passed. A post-checkpoint separation-of-concerns cleanup retained the API contracts and passed the full automated suite again. The repository-owned regression tests are in DeskOperationsTests.cs and LeaveOperationsTests.cs. The original verified working tree is preserved locally under `refs/checkpoints/ops02-mvp` on development, base 627f425. No shared database was updated.

Next agent: inspect the ref and working tree, read the revised roadmap and UI_BACKLOG, then wait for authorization for CLN-01/CLN-02. Continue to protect MediCare_ManualDev. Medical records and prescriptions are the next phase. Returning to a completed consultation currently exposes its operational history only. Owner manual OPS-01/OPS-02 review and final academic decisions remain open.

## FINAL-02 and REL-01 · 12 December 2026

The current academic candidate uses the FINAL-02 tree 6708106404902200a219c337fd2f7a4053277853, preserved at refs/checkpoints/final-ui and pre-release. See RELEASE.md for packaging, deployment gates and synthetic provisioning. The Azure target and provider credentials remain owner actions. Comprehensive owner acceptance is pending.
