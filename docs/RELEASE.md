# Academic release operations

## GitHub and Azure

Pushes and pull requests on development run the Windows verification job. It starts LocalDB, builds Release, runs both backend suites and the locked frontend, checks EF drift, publishes a same-origin application ZIP and emits an idempotent migration script. The artifact name identifies the commit. Use the manual workflow on development with deploy selected for CD.

An operator must configure a protected GitHub environment named academic-azure, limit it to development, and configure reviewers where the repository plan permits. Set AZURE_TENANT_ID, AZURE_CLIENT_ID, AZURE_SUBSCRIPTION_ID, ACADEMIC_APP_RESOURCE_ID and ACADEMIC_DATABASE_RESOURCE_ID. Federate the environment subject to an Entra application. Grant scoped deployment rights to the existing app and migration rights in the dedicated synthetic Azure SQL database. Allow the runner and app to reach SQL through approved networking. No provisioning or firewall expansion is performed by the workflow.

Use an existing Windows App Service with .NET 10, HTTPS Only, WebSockets and a single instance for the in-process SignalR connection registry. Use platform HTTPS termination, same-origin traffic, and restrictive diagnostic access. Suppress query strings in proxy/access logs because browser hub connections can include a short-lived bearer token. Configure Production, a private per-catalog path such as D:\home\data\MediCareAcademic and ConnectionStrings__DefaultConnection pointing at the dedicated Azure SQL server/catalog with encryption and certificate validation. Use managed identity for the runtime SQL connection where supported. Put independent Jwt__Key and Otp__HashKey secrets in secured app settings or Key Vault references. Never publish their values.

Confirm the DB resource ID, backup/restore point and synthetic-only ownership before dispatch. Deploy-AcademicAzure.ps1 checks the ARM resource and SQL identity, history prefix and required tables. The 15 migrations use SQL Server semantics including transaction-owned sp_getapplock, unique indexes and isolation levels; maintain the same connection and transaction boundaries. Azure concurrency still requires hosted acceptance. After migration, the workflow deploys the verified ZIP and checks readiness, SPA and anonymous clinical denial. For rollback redeploy the previous compatible artifact. For schema/data rollback restore to a new isolated catalog, validate it with its matching private-file backup, then switch configuration. Do not down-migrate a populated release or replace a shared database.

## Synthetic accounts and owner acceptance

On a confirmed empty demo catalog set InitialManager__Enabled=true, InitialManager__FullName, InitialManager__Email and a unique high-entropy InitialManager__Password through private settings. Start once, verify Manager login, disable the flag, remove the bootstrap password and restart. The empty-database guard must stay enabled in code. Manager creates a specialty and a synthetic Receptionist through Settings & staff. Register a synthetic Patient and apply as a Doctor from the access screen. The Manager approves that doctor and configures working hours and a published offering. Store the four distinct passwords only in the owner's password manager. Use controlled synthetic identities and addresses. No hosted accounts exist until the target is provisioned.

Run the manual guide against that dedicated target. Check HTTPS landing/assets, /api/health/ready, role navigation and directory, booking and retrieval, wrong-owner denial, connected notification revocation and released-document download. Upload a synthetic file, restart the app and compare the authorized downloaded bytes. A successful workflow dispatch alone does not establish these checks.

## Providers and security operations

Keep SendGrid__Enabled, Twilio__Enabled and AiAssistant__Enabled false until independently authorized. In-app notifications, SignalR, local appointment lookup and FAQ fallback work without them. See the manual guide for exact provider keys. Configure OTP SMTP through EmailSettings (Host, Port, UserName, Password, FromEmail and EnableSsl). Test only with an approved recipient, sender and budget. Revoke historical credentials with their issuers, replace credentials that were reused, rotate JWT and OTP keys, invalidate affected sessions and record issuer receipts privately. The current source scan cannot establish revocation. Production malware scanning, retention, backup/restore sign-off, comprehensive accessibility, load testing and owner UAT remain open.

## Recovery

Resolve refs/checkpoints/release-mvp locally and compare it with development and origin/development. Inspect safely with git show or create a separate worktree from the commit. Earlier tree checkpoints support git ls-tree and git diff. Keep MediCare_ManualDev outside all deployment and acceptance commands.
