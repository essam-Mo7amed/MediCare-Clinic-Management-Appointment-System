# MediCare · Clinic management and appointments

[Open MediCare](https://caremediclinic.runasp.net/) · [Sign in or register](https://caremediclinic.runasp.net/#/access) · [Doctor directory](https://caremediclinic.runasp.net/#/directory) · [دليل التجربة بالعربي](docs/TRY_AR.md)

Follow a clinic visit from booking and check-in to consultation, prescription and payment. This academic project is for **fictional data only**. Never upload personal documents, enter real health information or reuse a real password.

| What would you like to try? | Start here |
| --- | --- |
| Explore without installing anything | [Visit the website](https://caremediclinic.runasp.net/) and select **Find a doctor**. Select **العربية** for right-to-left navigation. |
| Register as a patient | [Try the hosted site](#try-the-hosted-site) with fictional information. |
| Book a visit or explore all four roles | [Run the local demo](#run-the-local-demo) with a populated clinic. |
| Review the project | [Infographic](Infographic/Infographic.png) · [Project documents](Documents/) · [41 workflow checks](docs/MANUAL_TESTING.md) |

## Try the hosted site

1. Open [Account access](https://caremediclinic.runasp.net/#/access). Choose **Create account** → **Patient**.
2. Enter a fictional name, a unique test email such as `visitor-48291@example.com` (change the digits) and a fictional phone number. Use a fresh password of at least eight characters with uppercase and lowercase letters, a digit and a symbol. Confirm it and choose **Register patient**.
3. **Sign in** with the same email and password. Open **Find a doctor**, **My records** or **Inbox**. New accounts start without a visit history. Refreshing the page requires signing in again.

The hosted directory returned **no doctors or specialties** on 17 December 2026. Booking requires an available doctor. For a complete visit, use the local demo below. Doctors need manager approval and receptionists need a staff account. Local sign-ins do not work on the public site.

## Run the local demo

On Windows, install [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows), [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Node.js 22.12+ or 24 with npm](https://nodejs.org/en/download) and [SQL Server Express LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb). No hosting account, email password or AI key is required.

[Download the source ZIP](https://github.com/essam-Mo7amed/MediCare-Clinic-Management-Appointment-System/archive/refs/heads/main.zip) and extract it, or clone the repository. Open PowerShell in the folder containing `DepiProject.sln` and `package.json`. Connect to the internet for the first setup.

```powershell
pwsh -NoProfile -File ./tools/New-DemoClinic.ps1 -Start
```

The command creates an isolated database with Arabic sample data, builds the UI and starts the API. Keep the terminal open. Once the server is listening, open **[local sign-in](http://127.0.0.1:55144/#/access)**.

Open the private **`accounts.json`** file at the path printed in the terminal. Use the email under the role you want and the generated `Password` value. Never share this file. Use separate browser profiles for simultaneous roles.

| Role | First action | What to check |
| --- | --- | --- |
| Patient | **Find a doctor** → **View details and times** | Choose a future date and slot, accept the terms, then **Confirm booking**. Check the reference in **Appointments**. |
| Receptionist | **Check-in desk** → **Waiting list** | Locate today's sample visits. Use **Register & book** to search for an existing patient. |
| Doctor | **Consultations** → **Notes & prescriptions** | Use the seeded checked-in visit. Complete a fictional consultation, then check released records as the patient. |
| Manager | **Settings & staff** → **Reports & exports** | Review the pending doctor application, filter by date and export a PDF or Excel report. |

**Stop** with Ctrl+C. **Resume** with the exact `Start-DemoClinic.ps1` command printed by the launcher. Running `New-DemoClinic.ps1` again creates another database and credentials. External mail, SMS and AI are disabled in the local demo. Some specialist forms and messages remain in English.

### Troubleshooting

| Symptom | What to do |
| --- | --- |
| Port 55144 is busy | Add `-Port 55145` to the command and use the printed URL. |
| LocalDB is unavailable | Check `SqlLocalDB.exe info`, then run `SqlLocalDB.exe start MSSQLLocalDB`. |
| Sign-in fails | Check the browser URL and the account file for the active local run. |
| Today's visit list is empty | Check the Cairo clinic date. Start a fresh clinic if the sample day has passed. |
| The page cannot reach the API | Check [local readiness](http://127.0.0.1:55144/api/health/ready) or [hosted readiness](https://caremediclinic.runasp.net/api/health/ready). |

## Development and deployment

React and Vite serve the frontend. ASP.NET Core 10 handles the API, Identity manages accounts, EF Core stores data in SQL Server and SignalR delivers notifications. For hot reload, use the [two-terminal setup](docs/DEMO_CLINIC.md). See [MonsterASP.NET deployment](docs/MONSTERASP.md) for production configuration. Keep credentials, database scripts and private attachments outside the public website.

```powershell
dotnet test DepiProject.sln -c Release -m:1
npm ci
npm run lint
npm test
npm run build
```

[Architecture](docs/ARCHITECTURE.md) · [Business rules](docs/BUSINESS_RULES.md) · [Manual acceptance](docs/MANUAL_ACCEPTANCE_GUIDE.md) · [Release operations](docs/RELEASE.md) · [Handover](docs/HANDOVER.md)
