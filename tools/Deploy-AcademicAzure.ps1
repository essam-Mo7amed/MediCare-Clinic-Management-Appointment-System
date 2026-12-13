# Manual workflow only. Resource IDs come from the protected academic-azure environment.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$package = 'artifacts/release'
if ((Get-Content "$package/revision.txt" -Raw).Trim() -ne $env:GITHUB_SHA) { throw 'Artifact revision mismatch' }
if ($env:APP_ID -notmatch '^/subscriptions/[^/]+/resourceGroups/([^/]+)/providers/Microsoft.Web/sites/([^/]+)$') { throw 'Set the approved Windows App Service resource ID' }
$group = $Matches[1]
$site = $Matches[2]
if ($env:DATABASE_ID -notmatch '^/subscriptions/[^/]+/resourceGroups/([^/]+)/providers/Microsoft.Sql/servers/([^/]+)/databases/([^/]+)$') { throw 'Set the dedicated academic Azure SQL database resource ID' }
$sqlGroup = $Matches[1]
$server = $Matches[2]
$database = $Matches[3]
if ($database -in 'master','MediCare_ManualDev') { throw 'Invalid demo catalog' }
$app = az webapp show -g $group -n $site -o json | ConvertFrom-Json
$db = az sql db show -g $sqlGroup -s $server -n $database -o json | ConvertFrom-Json
if ($app.id -ne $env:APP_ID -or $db.id -ne $env:DATABASE_ID -or !$app.httpsOnly -or $app.reserved) { throw 'Expected authorized HTTPS-only Windows site and academic SQL resources' }
$config = az webapp config show -g $group -n $site -o json | ConvertFrom-Json
if (!$config.webSocketsEnabled) { throw 'Enable WebSockets on the approved site' }
$settings = @{}
az webapp config appsettings list -g $group -n $site -o json | ConvertFrom-Json | ForEach-Object { foreach ($item in $_) { $settings[$item.name]=$item.value } }
foreach ($key in 'Jwt__Key','Otp__HashKey','ConnectionStrings__DefaultConnection','ClinicalDocuments__StoragePath') {
    if ([string]::IsNullOrWhiteSpace($settings[$key])) { throw "Configure $key in the App Service" }
}
if ($settings['ClinicalDocuments__StoragePath'] -notmatch '^[A-Z]:\\home\\data\\[A-Za-z0-9_-]+$') { throw 'Use a private persistent directory under the Windows App Service home/data share' }
if ($settings['ASPNETCORE_ENVIRONMENT'] -notin $null,'Production' -or $settings['DOTNET_ENVIRONMENT'] -notin $null,'Production') { throw 'Use Production hosting settings' }
$hostName = (az sql server show -g $sqlGroup -n $server --query fullyQualifiedDomainName -o tsv).Trim()
$cs = [System.Data.Common.DbConnectionStringBuilder]::new()
$cs.set_ConnectionString($settings['ConnectionStrings__DefaultConnection'])
$catalog = if ($cs.ContainsKey('Database')) { $cs['Database'] } else { $cs['Initial Catalog'] }
$source = if ($cs.ContainsKey('Server')) { $cs['Server'] } else { $cs['Data Source'] }
if ($catalog -ne $database -or ($source -replace '^tcp:','' -replace ',1433$','') -ne $hostName) { throw 'Runtime database differs from the selected migration target' }
if (!(Get-Command Invoke-Sqlcmd -ErrorAction SilentlyContinue)) { Install-Module SqlServer -Scope CurrentUser -Force -Repository PSGallery }
$access = (az account get-access-token --resource https://database.windows.net/ --query accessToken -o tsv).Trim()
$target = @{ ServerInstance=$hostName; Database=$database; AccessToken=$access; AbortOnError=$true; ErrorAction='Stop' }
$identity = Invoke-Sqlcmd @target -Query 'SELECT DB_NAME() AS Catalog, CAST(SERVERPROPERTY(''ServerName'') AS nvarchar(256)) AS HostName'
if ($identity.Catalog -ne $database -or ($identity.HostName -split '\.')[0] -ne $server) { throw 'Connected SQL identity mismatch' }
$expected = @(Get-ChildItem MediCare.Data/Migrations -Filter '*.Designer.cs' | Sort-Object Name | ForEach-Object { $_.Name.Replace('.Designer.cs','') })
function Read-History {
    Invoke-Sqlcmd @target -Query "IF OBJECT_ID(N'dbo.__EFMigrationsHistory') IS NOT NULL SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId ELSE IF EXISTS(SELECT 1 FROM sys.tables WHERE is_ms_shipped=0) THROW 51000,'Unknown nonempty catalog',1" | ForEach-Object MigrationId
}
$history = @(Read-History)
if ($expected.Count -ne 15 -or $history.Count -gt $expected.Count) { throw 'Unexpected migration inventory' }
for ($n=0; $n -lt $history.Count; $n++) { if ($expected[$n] -ne $history[$n]) { throw 'Existing history differs from the release' } }
Invoke-Sqlcmd @target -InputFile "$package/migrations.sql" -QueryTimeout 600 -DisableVariables
if ((@(Read-History) -join ',') -ne ($expected -join ',')) { throw 'Migration verification failed' }
Invoke-Sqlcmd @target -Query "IF OBJECT_ID('dbo.MedicalRecords') IS NULL OR OBJECT_ID('dbo.BookingRecords') IS NULL OR OBJECT_ID('dbo.ClinicalDocuments') IS NULL THROW 51000,'Missing required tables',1"
az webapp deploy -g $group -n $site --type zip --src-path "$package/application.zip" --output none
$origin = 'https://' + $app.defaultHostName
$ready = $false
foreach ($attempt in 1..24) {
    try { $ready = (Invoke-WebRequest "$origin/api/health/ready" -TimeoutSec 10).StatusCode -eq 200 } catch {}
    if ($ready) { break }
    Start-Sleep -Seconds 5
}
if (!$ready -or (Invoke-WebRequest $origin).Content -notmatch 'id="root"') { throw 'Hosted readiness or SPA smoke failed' }
if ((Invoke-WebRequest "$origin/api/clinical/patients/me/records" -SkipHttpErrorCheck).StatusCode -ne 401) { throw 'Unexpected anonymous clinical response' }
Write-Output "Deployment and basic smoke passed at $origin"
