[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{32}$')][string]$Run,
    [ValidateRange(1024,65535)][int]$Port = 55144
)
$ErrorActionPreference = 'Stop'
$file = Join-Path $env:LOCALAPPDATA "MediCare/Demos/$Run/accounts.json"
$demo = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
if ($demo.Database -cnotmatch '^MediCare_ARC01_[a-f0-9]{32}$') { throw 'Invalid demo database' }
$settings = @{
    DOTNET_ENVIRONMENT = 'Testing'
    ASPNETCORE_ENVIRONMENT = 'Testing'
    ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=$($demo.Database);Integrated Security=true;TrustServerCertificate=true"
    ClinicalDocuments__StoragePath = Join-Path $env:TEMP "$($demo.Database)/clinical"
    InitialManager__Enabled = 'false'
    Jwt__Key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
    Jwt__Issuer = 'demo-api'
    Jwt__Audience = 'demo-browser'
    Otp__HashKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
    SendGrid__Enabled = 'false'
    Twilio__Enabled = 'false'
    EmailSettings__Host = '127.0.0.1'
    EmailSettings__Port = '1'
    AiAssistant__Enabled = 'false'
}
$original = @{}
try {
    foreach ($name in $settings.Keys) {
        $original[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $settings[$name])
    }
    dotnet run --project "$PSScriptRoot/../DepiProject" -c Release --no-launch-profile --urls "http://127.0.0.1:$Port"
    if ($LASTEXITCODE) { throw 'Demo API stopped with an error' }
} finally {
    foreach ($name in $original.Keys) { [Environment]::SetEnvironmentVariable($name, $original[$name]) }
}
