# Engineering baseline

Use [discovery](REQUIREMENTS_DISCOVERY.md) for source clauses and [audit](CURRENT_STATE_AUDIT.md) for the pre-recovery snapshot. The user authorized recovery and incremental N-Tier planning. Seven days is the delivery horizon. Existing SQL-backed registration, approval, directory and availability behavior is the starting point. UI-01 connects React authentication, doctor review, directory and availability to the API. See [local startup](ARCHITECTURE.md#running-the-integrated-frontend-locally).

## Development setup

From the repository root use Node/npm with package-lock.json (`npm ci`), then `npm run dev`. Use `npm run lint`, `npm test` and `npm run build` to verify. The historical static run instructions describe an earlier prototype. For the API use `dotnet build DepiProject.sln`. The committed host is net8.0/Microsoft packages 8.0.34; the existing working copy targets net10.0/10.0.15. Use the SDK matching the checkout. Swashbuckle stays at 6.6.2. See [decisions](DECISIONS.md) for servicing and release follow-up.

### Private development configuration

The host already declares a UserSecretsId. In Development, ASP.NET Core reads user secrets for DepiProject. Keep production values in protected host settings or a secret manager. Never place them in React/VITE variables. Set the following keys on the developer machine. User secrets are a per-user development store, not a production vault.

| Keys | Supply |
|---|---|
| ConnectionStrings:DefaultConnection | Dedicated local SQL Server / LocalDB database with the existing schema. Startup reads and may write roles and the manager before listening. Verify the database identity first |
| Jwt:Key, Otp:HashKey | Two independent cryptographically generated secrets. Keep issuer/audience consistent between issuer and validator |
| InitialManager:Enabled, InitialManager:Email, InitialManager:Password, InitialManager:FullName | Opt in only for first provisioning on a migrated database with zero users. Startup creates the account and its Manager membership in one transaction |
| EmailSettings:Host, Port, UserName, Password, FromEmail, FromName, EnableSsl | Authorized development SMTP settings or a private test mail sink for recovery testing. Ordinary directory/login do not require SMTP delivery |

For a first-time development setup, this PowerShell example generates private keys in memory and prompts for private values without echoing them. It intentionally replaces the listed keys; use once per new environment. Input is passed to dotnet through stdin. Set the SMTP fields when testing recovery.

```powershell
function Read-PrivateValue($label) {
    [Net.NetworkCredential]::new('', (Read-Host $label -AsSecureString)).Password
}
function New-DevelopmentKey {
    [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
}
$clinicSettings = @{
    'ConnectionStrings:DefaultConnection' = Read-PrivateValue 'Private development SQL connection'
    'Jwt:Key' = New-DevelopmentKey
    'Otp:HashKey' = New-DevelopmentKey
    'InitialManager:Enabled' = 'true'
    'InitialManager:Email' = Read-Host 'Synthetic manager email'
    'InitialManager:FullName' = Read-Host 'Synthetic manager name'
    'InitialManager:Password' = Read-PrivateValue 'New manager password'
}
$clinicSettings | ConvertTo-Json | dotnet user-secrets set --project DepiProject
Remove-Variable clinicSettings
```

Use the same stdin JSON mechanism for private SMTP fields. Avoid listing secrets or recording terminal inputs. Start a privately provisioned development host with `dotnet run --project DepiProject --launch-profile https`. The existing seven migrations must already be applied to that local database. Do not point startup or migration commands at a shared database for a smoke test. Use synthetic data for all demo and test runs.

After the first successful Manager login, remove InitialManager:Enabled and the three bootstrap identity settings from the private configuration, then restart. No bootstrap settings are needed for routine startup. On a populated database startup leaves existing users and memberships alone. Recovery of privileged access in an existing environment requires an administrator-controlled identity procedure.

### Rotation required outside this checkout

The administrator of **each environment that trusted the tracked values** must replace the JWT signing key (invalidate existing sessions), replace the OTP HMAC key and expire outstanding recovery requests, revoke/replace the SMTP provider password and review mail activity. Update private settings on each instance, restart and verify fresh login, rejection of prior tokens and recovery with a test recipient. Repository history and remote main/development may still contain the previous values. Record who rotated what, when and verification results without values. Source cleanup cannot revoke credentials. No rotation is confirmed.
