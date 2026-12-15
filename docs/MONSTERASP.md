# MediCare on MonsterASP.NET

This is an academic deployment for synthetic data. One Windows ASP.NET Core 10 site serves both React and the API. Use a dedicated Microsoft SQL Server database. Never upload the local demo database or account files.

## 1. Prepare the database

1. Download the GitHub Actions artifact for the desired commit and unzip it on your computer. Keep the inner `application.zip` intact. Keep `migrations.sql`, this guide and `revision.txt` off the web server.
2. Create a new MSSQL database in the MonsterASP panel. For a redeployment, verify the database name and existing migration history first. Back up SQL and private attachments and stop writes before an upgrade. Do not apply the script to an unrelated or unrecognized schema.
3. Run the complete `migrations.sql` against that database with SQL Server Management Studio or the panel's SQL script importer. The script includes GO batches and checks EF migration history. Stop on any error.
4. Verify 15 rows and the last entry `20261211113824_NotificationsAndDelivery` before starting this version.

~~~sql
SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT DB_NAME() AS TargetDatabase, OBJECT_ID('dbo.EventDispatches') AS EventsTable,
       OBJECT_ID('dbo.PaymentTransactions') AS PaymentsTable;
~~~

Both table IDs must have values. Use the connection string for the hosted website from the panel. Keep it out of the public directory and source control.

## 2. Configure the website

Choose ASP.NET Core 10 and HTTPS. Enable WebSockets for live notifications where available. Open **Scripting → Environment variables** and set these names exactly, using double underscores.

| Name | Value |
| --- | --- |
| ASPNETCORE_ENVIRONMENT | Production |
| ConnectionStrings__DefaultConnection | The hosted MSSQL connection string for the database just prepared |
| Jwt__Key | A private random key, at least 32 bytes |
| Otp__HashKey | A second, independently generated key, at least 32 bytes |
| ClinicalDocuments__StoragePath | An absolute, persistent, writable folder outside the publicly served files. If omitted, the app uses App_Data/ClinicalDocuments beside the API DLL. Preserve that folder during upgrades. |

Generate two different secrets locally in PowerShell 7. Store each output in a password manager and the corresponding panel setting. Never send them in chat.

~~~powershell
1..2 | ForEach-Object { [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48)) }
~~~

For the first startup on an empty user database set `InitialManager__Enabled=true`, `InitialManager__FullName`, `InitialManager__Email` and a strong unique `InitialManager__Password`. Use a long password with upper and lowercase letters, a digit and a symbol. Do this before allowing registration. The bootstrap skips databases that already have users. Verify the manager login, set the flag to false, remove the bootstrap password and restart the site.

For password recovery set `EmailSettings__Host`, `EmailSettings__Port`, `EmailSettings__UserName`, `EmailSettings__Password`, `EmailSettings__FromEmail`, `EmailSettings__FromName` and `EmailSettings__EnableSsl` using your SMTP provider's settings. Verify actual delivery to a controlled inbox. An accepted request alone does not prove delivery. The local Gemini demo is Development-only. Leave optional AI, SMS and notification email providers disabled until configured.

## 3. Publish and verify

1. Open File Manager. Upload only `application.zip` to a staging location outside the public folder and extract its contents into the site's `/wwwroot`. On upgrades stop the site before replacing binaries and preserve private files.
2. Check that `/wwwroot/web.config` and `/wwwroot/DepiProject.dll` sit together. Keep the nested `/wwwroot/wwwroot/index.html` intact. This inner directory is the static React site. No Node server or separate frontend host is required.
3. Restart the site. Check the HTTPS home page, Arabic switch, doctor directory and login. Verify `/api/health/ready` returns 200, and anonymous `/api/clinical/patients/me/records` returns 401. Test a synthetic booking and authorized attachment download after a restart. Check the document cannot be read from a public URL. Check reminder processing after idle periods on the selected plan.
4. If checks fail, take the site offline and restore the last compatible ZIP, SQL backup and private documents as a matching set.

Official instructions cover [ZIP deployment](https://help.monsterasp.net/websites/deploy/zip-file), [environment variables](https://help.monsterasp.net/websites/configuration/environment-variables), [SQL management](https://help.monsterasp.net/databases/mssql/ssms) and [SQL connections](https://help.monsterasp.net/databases/mssql/secure-connection).
