# Creates a new isolated demo. Never accepts a connection string or a database name.
[CmdletBinding()]
param(
    [switch]$Start,
    [ValidateRange(1024,65535)][int]$Port = 55144
)
$ErrorActionPreference = 'Stop'
if ($Start) {
    foreach ($tool in 'dotnet','node','npm.cmd','SqlLocalDB.exe') {
        if (!(Get-Command $tool -ErrorAction SilentlyContinue)) { throw "Missing $tool. See docs/DEMO_CLINIC.md." }
    }
    if ([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains $Port) {
        throw "Port $Port is in use. Choose another with -Port."
    }
    SqlLocalDB.exe start MSSQLLocalDB
    if ($LASTEXITCODE) { throw 'Start the MSSQLLocalDB instance before creating a demo.' }
}
$run = [guid]::NewGuid().ToString('N')
$old = $env:MEDICARE_DEMO_RUN
try {
    $env:MEDICARE_DEMO_RUN = $run
    dotnet test "$PSScriptRoot/../tests/MediCare.IntegrationTests" -c Release --filter 'FullyQualifiedName~DemoClinicTests.SeedSyntheticClinic'
    if ($LASTEXITCODE) { throw 'Demo setup failed' }
    $file = Join-Path $env:LOCALAPPDATA "MediCare/Demos/$run/accounts.json"
    if (!(Test-Path -LiteralPath $file)) { throw 'Missing local demo manifest' }
    "Sign-in details saved to $file"
    if ($Start) {
        "Restart with pwsh -File ./tools/Start-DemoClinic.ps1 -Run $run -WithUi -Port $Port"
        & "$PSScriptRoot/Start-DemoClinic.ps1" -Run $run -Port $Port -WithUi
    } else {
        "Start the API with pwsh -File ./tools/Start-DemoClinic.ps1 -Run $run -Port $Port"
    }
} finally { $env:MEDICARE_DEMO_RUN = $old }
