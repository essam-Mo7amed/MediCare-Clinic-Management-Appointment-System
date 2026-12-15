# Academic release operations

## GitHub and MonsterASP.NET

Pushes and pull requests on main and development run the Windows verification job. The workflow also supports manual builds. It packages the website, the idempotent SQL script, the commit ID and [deployment instructions](MONSTERASP.md). Deployment is manual. The former Azure workflow is inactive.

## Synthetic accounts and owner acceptance

On a confirmed empty demo catalog set InitialManager__Enabled=true, InitialManager__FullName, InitialManager__Email and a unique high-entropy InitialManager__Password through private settings. Start once, verify Manager login, disable the flag, remove the bootstrap password and restart. The empty-database guard must stay enabled in code. Manager creates a specialty and a synthetic Receptionist through Settings & staff. Register a synthetic Patient and apply as a Doctor from the access screen. The Manager approves that doctor and configures working hours and a published offering. Store the four distinct passwords only in the owner's password manager. Use controlled synthetic identities and addresses. No hosted accounts exist until the target is provisioned.

Run the manual guide against that dedicated target. Check HTTPS landing/assets, /api/health/ready, role navigation and directory, booking and retrieval, wrong-owner denial, connected notification revocation and released-document download. Upload a synthetic file, restart the app and compare the authorized downloaded bytes. A successful workflow dispatch alone does not establish these checks.

## Providers and security operations

Keep SendGrid__Enabled, Twilio__Enabled and AiAssistant__Enabled false until independently authorized. In-app notifications, SignalR, local appointment lookup and FAQ fallback work without them. See the manual guide for exact provider keys. Configure OTP SMTP through EmailSettings (Host, Port, UserName, Password, FromEmail and EnableSsl). Test only with an approved recipient, sender and budget. Revoke historical credentials with their issuers, replace credentials that were reused, rotate JWT and OTP keys, invalidate affected sessions and record issuer receipts privately. The current source scan cannot establish revocation. Production malware scanning, retention, backup/restore sign-off, comprehensive accessibility, load testing and owner UAT remain open.

## Recovery

Use the revision.txt file to identify the exact release commit and compare it with origin/main. Inspect safely with git show or create a separate worktree from the commit. Earlier tree checkpoints support git ls-tree and git diff. Keep MediCare_ManualDev outside all deployment and acceptance commands.
