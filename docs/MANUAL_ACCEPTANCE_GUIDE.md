# MediCare Owner Manual Acceptance Guide

Concise, executable verification guide for **Development** local acceptance testing against your manual SQL Server LocalDB database (`MediCare_ManualDev`).

---

## 1. Backup & Safe Migration Upgrade (to Migration 15)

Before upgrading `MediCare_ManualDev` from migration 13 (`20261211090105_ClinicalMvpCompletion`) or 14 (`20261211103634_FinanceBillingPayments`) to migration 15 (`20261211113824_NotificationsAndDelivery`), take a native SQL Server backup first:

```powershell
# 1. Confirm current applied migrations on MediCare_ManualDev
sqlcmd -S "(localdb)\MSSQLLocalDB" -d MediCare_ManualDev -E -Q "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId;"

# 2. Create a clean local backup before upgrading
$backupPath = Join-Path $env:TEMP ("MediCare_ManualDev_pre15_" + (Get-Date -Format "yyyyMMdd_HHmmss") + ".bak")
sqlcmd -S "(localdb)\MSSQLLocalDB" -d master -E -Q "BACKUP DATABASE [MediCare_ManualDev] TO DISK = N'$backupPath' WITH INIT, FORMAT;"

# 3. Apply pending additive migrations (up to #15 NotificationsAndDelivery)
$repo = "C:\DEPI Project\MediCare-Clinic-Management-Appointment-System"
$ef = Join-Path $env:LOCALAPPDATA "MediCare\ef-10.0.15\dotnet-ef.exe"
Set-Location $repo
& $ef database update --project MediCare.Data --startup-project DepiProject --context DepiDbContext --connection "Server=(localdb)\MSSQLLocalDB;Database=MediCare_ManualDev;Integrated Security=True;TrustServerCertificate=True;"

# 4. Confirm zero pending model changes
& $ef migrations has-pending-model-changes --project MediCare.Data --startup-project DepiProject --context DepiDbContext
```

---

## 2. Local Startup Commands (Development)

Run the API and React dev server in two separate PowerShell terminals (use User Secrets for JWT/OTP/initial manager keys; never commit secrets):

```powershell
# Terminal 1: ASP.NET Core API (https://localhost:5001 or http://localhost:5001)
Set-Location "C:\DEPI Project\MediCare-Clinic-Management-Appointment-System\DepiProject"
dotnet run --launch-profile http
```

```powershell
# Terminal 2: React + Vite dev server (with /api HTTP + WebSocket proxy)
Set-Location "C:\DEPI Project\MediCare-Clinic-Management-Appointment-System"
npm run dev
```

- Open Swagger UI: `http://localhost:5001/swagger/index.html` (and check `/swagger/v1/swagger.json` returns `200`).
- Open Frontend App: `http://localhost:5173` (or the Vite port printed in Terminal 2).

---

## 3. Required Synthetic Accounts

Use synthetic addresses only (never real patient records or production credentials):

| Role | Example Synthetic Account | How Created |
|---|---|---|
| Manager | `manager.manual@clinic.local` | Seeded via `InitialManager` User Secrets or existing Manager row |
| Doctor | `doctor.manual@clinic.local` | Register on `#/access` (`Account type: Doctor`), then approved by Manager |
| Receptionist | `reception.manual@clinic.local` | Created by signed-in Manager in **Settings & staff** (`ManagerStaffAdmin`) |
| Patient | `patient.manual@clinic.local` | Self-registered on `#/access` (`Account type: Patient`) |
| Clinic-Only Patient | `Walk-In Guest` (`01055551234`, no email) | Created by Receptionist in **Register & book** |

---

## 4. End-to-End Clinic Acceptance Journey

1. **Manager Setup & User Administration (`manager.manual@clinic.local`)**
   - Sign in on `#/access`. Open **Settings & staff** (`#/workspace/manager/settings`).
   - Approve pending Doctor (`doctor.manual@clinic.local`). Create Receptionist (`reception.manual@clinic.local`, strong password, valid phone e.g. `01099998888`).
   - Open **Schedule & leave** (`#/workspace/manager/managerSchedule`). Publish a `30`-minute consultation fee (`250.00 EGP`) and add working hours covering tomorrow/today (`09:00`–`17:00`).
   - *SQL Check:* `SELECT Email, IsActive FROM AspNetUsers;` and `SELECT ApprovalStatus FROM Doctors;`.

2. **Patient Booking, SignalR Live Bell & Clinic Assistant (`patient.manual@clinic.local`)**
   - Sign in. On **Overview** (`#/workspace/patient/home`), verify live summary tiles + **Account & profile** (`#/workspace/patient/profile`).
   - Open **Inbox** (`#/workspace/patient/inbox`) and verify `Real-time SignalR: Connected`.
   - On **Find a doctor**, choose `doctor.manual@clinic.local`, pick a valid future slot `>= 2` hours ahead, check consent, and click **Confirm booking**.
   - Within ~5 seconds, verify TopBar **Notifications** badge increments via SignalR without page reload; click into Inbox, click **Mark read**, sign out/reload, and sign back in to confirm `IsRead` persisted.
   - Click **Assistant** in the top bar: ask `"What specialties and cancellation policy apply?"` (expects `FAQ fallback mode active` unless OpenAI is enabled), ask `"Show my upcoming appointments"` (`LocalClinicData`), and ask `"Diagnose my symptoms and prescribe medication"` (expects `Safety boundary` refusal).
   - *SQL Check:* `SELECT [Type], Title, IsRead, EmailStatus, SmsStatus FROM Notifications;` and `SELECT Reference, Fee, Currency FROM BookingRecords;`.

3. **Receptionist Walk-In, Check-In & Consultation Lifecycle (`reception.manual@clinic.local` & `doctor.manual@clinic.local`)**
   - Receptionist signs in → **Register & book** → creates Walk-In Guest (`01055551234`, no account) and books next slot (`EventDispatches` generates only Doctor notification, never a fabricated Guest account).
   - On clinic day (**Check-in desk**), Receptionist clicks **Check in** for the online patient (`CheckedIn`). Confirm **Waiting list** displays arrival time and waiting minutes.
   - Doctor signs in → **Consultations** → clicks **Start consultation** (`InProgress`) → clicks **Open clinical record** → saves symptoms/diagnosis/allergy/treatment/internal note + prescription + private file upload → clicks **Finalize**, **Release** record/prescription, then clicks **Complete consultation** (`Completed`).
   - Patient signs in → **My records** → confirms released diagnosis/prescription/document download works while **Internal notes** remain hidden; tests **Print** preview.

4. **Billing & Manual Payments (`reception.manual@clinic.local` & `manager.manual@clinic.local`)**
   - Receptionist opens **Collections** (`#/workspace/receptionist/collections`), selects the completed `250.00 EGP` visit, records `100.00 EGP` (`Cash`) → status `PartiallyPaid` (`150.00 EGP` remaining); records `150.00 EGP` (`Card`) → status `Paid`.
   - Patient opens **Billing** (`#/workspace/patient/billing`) → verifies `250.00 EGP` charged, `250.00 EGP` paid, `0.00 EGP` outstanding.
   - Manager opens **Overview** (`#/workspace/manager/operations`) → verifies KPI tiles & Chart.js charts reflect `250.00 EGP` recorded revenue, and downloads PDF & Excel reports on **Reports & exports** (`#/workspace/manager/reports`).

5. **Leave Approval, Replacement Booking & Unresolved Contact Task**
   - Patient books another future appointment (`v1`). Doctor submits a leave request covering that slot (`#/workspace/doctor/doctorSchedule`).
   - Manager opens **Schedule & leave**, clicks **Preview impact**, acknowledges, and approves leave (`ClinicCancelled` + `ContactTask` created atomically).
   - Receptionist opens **Contact work**, logs one `Unreachable` attempt, then selects an agreed replacement slot and clicks **Confirm replacement booking** → new `ReplacementBooked` reservation linked cleanly.

---

## 5. Negative Authorization Checks

- **Unauthenticated API / SignalR:** `GET /api/notifications`, `POST /api/assistant/ask`, `GET /api/finance/charges`, and connecting to `/api/hubs/notifications` without JWT must return `401`.
- **Cross-Patient Isolation:** Patient B attempting `GET /api/clinical/patients/me/records`, `GET /api/clinical/documents/{docIdFromPatientA}/download`, or `POST /api/notifications/{notifIdFromPatientA}/read` receives `404` / empty results.
- **Role Segregation:** Receptionist/Manager accessing `/api/clinical/*` receives `403`. Doctor accessing `/api/finance/charges` or `/api/Manager/*` receives `403`.
- **Account Deactivation:** Manager sets a staff/patient account to disabled on **Settings & staff**; existing JWTs immediately receive `401` on HTTP and SignalR handshake.

---

## 6. External Provider Readiness & Live Smoke Configuration

When external keys are omitted (`Enabled = false`, default in Dev/Test), SendGrid and Twilio return `DeliveryOutcome.Skipped` cleanly without blocking bookings, and the Assistant operates in explicit `FaqFallback` mode. To run authorized external smoke checks using User Secrets:

```powershell
Set-Location "C:\DEPI Project\MediCare-Clinic-Management-Appointment-System\DepiProject"

# SendGrid (Email notifications + reminders)
dotnet user-secrets set "SendGrid:Enabled" "true"
dotnet user-secrets set "SendGrid:ApiKey" "<SENDGRID_API_KEY>"
dotnet user-secrets set "SendGrid:FromEmail" "<VERIFIED_SENDER_EMAIL>"
dotnet user-secrets set "SendGrid:FromName" "MediCare Clinic"

# Twilio (SMS operational reminders)
dotnet user-secrets set "Twilio:Enabled" "true"
dotnet user-secrets set "Twilio:AccountSid" "<TWILIO_ACCOUNT_SID>"
dotnet user-secrets set "Twilio:AuthToken" "<TWILIO_AUTH_TOKEN>"
dotnet user-secrets set "Twilio:FromNumber" "<E164_SENDER_NUMBER>"

# OpenAI-Compatible Assistant (LLM responses beyond FaqFallback)
dotnet user-secrets set "AiAssistant:Enabled" "true"
dotnet user-secrets set "AiAssistant:Endpoint" "https://api.openai.com/v1/chat/completions"
dotnet user-secrets set "AiAssistant:ApiKey" "<OPENAI_API_KEY>"
dotnet user-secrets set "AiAssistant:Model" "gpt-4o-mini"
```

*Smoke check note:* Verify only with authorized opt-in test recipients; `Notifications` SQL rows update `EmailStatus`/`SmsStatus` from `Skipped` → `Sent` (or `Failed` with truncated error detail after up to 3 attempts).

## FINAL-02 and REL-01 · 12 December 2026

For the release candidate use the dedicated synthetic database and four-role provisioning steps in RELEASE.md. The historical ManualDev procedure above is owner-controlled. Record local, CI and hosted results separately. Check existing connected notifications after revocation, protected attachment bytes after restart and the application release revision.
