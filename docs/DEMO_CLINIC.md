# Local clinic demo

## Try the app in one terminal

Follow the [Windows prerequisites](../README.md#run-the-local-demo) or the [Arabic guide](TRY_AR.md). From the repository root run the following command.

~~~powershell
pwsh -NoProfile -File ./tools/New-DemoClinic.ps1 -Start
~~~

Wait for the server to listen and open [the demo](http://127.0.0.1:55144/#/access). Copy the printed resume command and the path to the private account file. This mode serves the built UI and API at the same address. Only the web subfolder is public. For the same clinic on another port, change the port in the resume command.

## Two terminals for frontend development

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

The three completed visits cost EGP 300 each. Cash and card collections total EGP 400 and leave EGP 500 outstanding. The demo exercises database and API workflows. See the [offline walkthrough](MANUAL_TESTING.md).

## Release

Follow the [MonsterASP.NET instructions](MONSTERASP.md). Keep this local demo separate from the hosted database.
