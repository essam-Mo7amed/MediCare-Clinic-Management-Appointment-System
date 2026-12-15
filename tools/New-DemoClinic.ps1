# Creates a new isolated demo. Never accepts a connection string or a database name.
$ErrorActionPreference = 'Stop'
$run = [guid]::NewGuid().ToString('N')
$old = $env:MEDICARE_DEMO_RUN
try {
    $env:MEDICARE_DEMO_RUN = $run
    dotnet test "$PSScriptRoot/../tests/MediCare.IntegrationTests" -c Release --filter 'FullyQualifiedName~DemoClinicTests.SeedSyntheticClinic'
    if ($LASTEXITCODE) { throw 'Demo setup failed' }
    $file = Join-Path $env:LOCALAPPDATA "MediCare/Demos/$run/accounts.json"
    if (!(Test-Path -LiteralPath $file)) { throw 'Missing local demo manifest' }
    "Sign-in details saved to $file"
    "Start with pwsh -File ./tools/Start-DemoClinic.ps1 -Run $run"
} finally { $env:MEDICARE_DEMO_RUN = $old }
