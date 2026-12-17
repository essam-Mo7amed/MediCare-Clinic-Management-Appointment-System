[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{32}$')][string]$Run,
    [ValidateRange(1024,65535)][int]$Port = 55144,
    [switch]$WithUi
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
if ($WithUi) {
    # Serve only the compiled browser files. The private manifest stays outside the web root.
    $webRoot = Join-Path (Split-Path $file) 'web'
    Push-Location "$PSScriptRoot/.."
    $previousApi = $env:VITE_API_BASE_URL
    try {
        $env:VITE_API_BASE_URL = '/api'
        if (!(Test-Path -LiteralPath 'node_modules/.bin/vite.cmd')) {
            npm.cmd ci
            if ($LASTEXITCODE) { throw 'Could not install the locked frontend dependencies.' }
        }
        npm.cmd run build -- --outDir $webRoot
        if ($LASTEXITCODE -or !(Test-Path -LiteralPath "$webRoot/index.html")) { throw 'Frontend build failed.' }
    } finally {
        $env:VITE_API_BASE_URL = $previousApi
        Pop-Location
    }
    $settings['ASPNETCORE_WEBROOT'] = $webRoot
    $settings['Logging__LogLevel__Microsoft.EntityFrameworkCore'] = 'Warning'
    "Resume this clinic: pwsh -File ./tools/Start-DemoClinic.ps1 -Run $Run -WithUi -Port $Port"
    "When the API is listening, open http://127.0.0.1:$Port/#/access"
    "Private sign-in details: $file"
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
