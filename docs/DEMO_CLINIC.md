# Local clinic demo

Run from the repository root in PowerShell 7 on Windows with .NET 10 and SQL Server LocalDB. Start the LocalDB instance first if needed.

~~~powershell
pwsh -File ./tools/New-DemoClinic.ps1
~~~

Each successful run prints a new run ID, the local accounts file path and the command to start the API. Keep the file private. It contains the generated password for this isolated clinic. A normal test run discards its temporary database. The demo command retains only a fresh database after the scenario passes. Never share or deploy this database. Generate a fresh clinic when today's appointments are stale.

Start the API using the printed command, then run these commands in a second terminal.

~~~powershell
npm ci
$env:MEDICARE_API_TARGET = 'http://127.0.0.1:55144'
npm run dev
~~~

Open the Vite URL. Use separate browser profiles for simultaneous roles. The launcher uses the Testing environment and disables external mail, SMS and AI. It generates new JWT and OTP keys at startup. Sign in again after a restart. The attachment is temporary and may disappear after Windows cleans the temp directory.

| Sign-in | What to check |
| --- | --- |
| Manager | Four specialties, three approved doctors, one pending application, leave decisions and finance reports |
| Receptionist | Today's appointments, waiting patient, missed visit, walk-in registration, contact work and collections |
| Doctor | Daily hours, checked-in visit, completed visits, prescriptions and pending leave |
| Patient | Future appointments, cancellations, released records, demo attachment, notifications and billing |

The three completed visits cost EGP 300 each. Cash and card collections total EGP 400 and leave EGP 500 outstanding. The demo exercises database and API workflows. Open `/#/review` and use the language control to review all 41 scenarios in Arabic or English. Test statuses survive language changes. The English and Arabic versions use the same test IDs.

## Release

Pushes and pull requests to main and development run verification and packaging. Deployment requires an explicit manual MediCare release run with deploy enabled and the protected academic-azure environment configured. Confirm the approved app, SQL database, persistent private document path, identity permissions and production secrets before triggering deployment. The release includes the existing main UI, API and idempotent migrations. No demo generator runs in the published API. Gemini demo settings apply only in Development.

### Azure prerequisites

Set up the GitHub environment `academic-azure` with deployment approval, Azure federated credentials for the environment and the variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `ACADEMIC_APP_RESOURCE_ID` and `ACADEMIC_DATABASE_ID`. Use full resource IDs for the last two. Give the deployment identity access to the target site and database, including SQL migration permissions. Back up the target before applying migrations.

Use a Windows App Service with .NET 10, HTTPS and WebSockets. Set `ConnectionStrings__DefaultConnection` to the dedicated Azure SQL catalog and configure independent `Jwt__Key` and `Otp__HashKey` secrets, each at least 32 bytes. Set `ClinicalDocuments__StoragePath` under the private App Service home data folder. Configure SMTP and the initial manager separately. The release workflow validates database identity before migration and checks readiness, the home page and anonymous denial after deployment.
