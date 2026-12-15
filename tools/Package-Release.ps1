[CmdletBinding()]
param([Parameter(Mandatory)][string]$EfTool)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = (Resolve-Path "$PSScriptRoot/..").Path
Push-Location $repo
try {
    if (!(Test-Path -LiteralPath 'dist/index.html')) { throw 'Build the React application first.' }
    $output = Join-Path $repo 'artifacts/release'
    [void][IO.Directory]::CreateDirectory($output)
    $stage = Join-Path ([IO.Path]::GetTempPath()) ('medicare-publish-' + [guid]::NewGuid())
    dotnet publish DepiProject/DepiProject.csproj -c Release --no-restore --no-build -o $stage
    $public = [IO.Directory]::CreateDirectory((Join-Path $stage 'wwwroot'))
    Copy-Item dist/* -Destination $public.FullName -Recurse
    if (Test-Path "$stage/App_Data") { throw 'Unexpected private data in deployment output' }
    # IIS needs web.config at the ZIP root. Only the inner wwwroot is public.
    foreach ($file in 'web.config','DepiProject.dll','wwwroot/index.html') {
        if (!(Test-Path -LiteralPath (Join-Path $stage $file))) { throw "Missing $file" }
    }
    if (Get-ChildItem $stage -Recurse -File | Where-Object {
        $_.Name -match '^(accounts|secrets|appsettings[.].+)[.]json$|[.](bak|mdf|ldf|sql|publishsettings|pubxml)$|^[.]env'
    }) { throw 'Unexpected settings, database or deployment files in the website' }
    # Never ship a developer's local connection string, SMTP password or provider settings.
    @{
        Jwt = @{ Issuer = 'MediCare'; Audience = 'MediCare.Web' }
        Logging = @{ LogLevel = @{ Default = 'Warning'; Microsoft = 'Warning' } }
        AllowedHosts = '*'
    } | ConvertTo-Json -Depth 5 | Set-Content -Encoding utf8 "$stage/appsettings.json"
    if (Get-ChildItem "$stage/wwwroot" -Filter '*.js' -Recurse |
        Select-String -SimpleMatch -Pattern 'medicare.manual.v1','Test guide','review.current','/review') {
        throw 'Manual review code must not ship in the website'
    }
    Copy-Item docs/MONSTERASP.md -Destination "$output/MONSTERASP.md" -Force
    $env:DOTNET_ENVIRONMENT = 'Testing'
    $env:ASPNETCORE_ENVIRONMENT = 'Testing'
    $env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=MediCare_DesignOnly;Integrated Security=true;TrustServerCertificate=true'
    $efArgs = @('--project','MediCare.Data','--startup-project','DepiProject','--context','DepiDbContext','--configuration','Release','--no-build')
    & $EfTool migrations has-pending-model-changes @efArgs
    & $EfTool migrations script --idempotent -o "$output/migrations.sql" @efArgs
    git rev-parse HEAD | Set-Content "$output/revision.txt"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, "$stage.zip")
    Copy-Item -LiteralPath "$stage.zip" -Destination "$output/application.zip" -Force
} finally { Pop-Location }
