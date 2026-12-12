# Run with the application stopped and its dedicated per-database storage directory.
# Report by default. -Quarantine moves abandoned files into a private recovery folder.
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$Server,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_]+$')][string]$Database,
    [Parameter(Mandatory)][string]$StorageRoot,
    [switch]$Quarantine
)
$ErrorActionPreference = 'Stop'
$root = Get-Item -LiteralPath $StorageRoot
if (!$root.PSIsContainer -or ($root.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw "Choose the physical private storage directory."
}
$rows = @(sqlcmd -b -E -S $Server -d $Database -h -1 -W -Q 'SET NOCOUNT ON; SELECT StorageKey FROM dbo.ClinicalDocuments')
if ($LASTEXITCODE) { throw "Cannot read the clinical document inventory." }
$known = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($row in $rows) {
    $key = $row.Trim()
    if (!$key) { continue }
    if ($key -notmatch '^[0-9a-f]{32}$') { throw "Unexpected storage key. Inventory requires review." }
    [void]$known.Add($key)
}
foreach ($key in $known) {
    if (!(Test-Path -LiteralPath (Join-Path $root.FullName $key) -PathType Leaf)) {
        [pscustomobject]@{ State = 'Missing referenced file'; Key = $key }
    }
}
$destination = Join-Path $root.FullName 'quarantine'
foreach ($file in Get-ChildItem -LiteralPath $root.FullName -File) {
    if ($file.Name -notmatch '^[0-9a-f]{32}(\.tmp)?$' -or $known.Contains($file.Name)) { continue }
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
    [pscustomobject]@{ State = 'Unreferenced'; Key = $file.Name }
    if ($Quarantine -and $PSCmdlet.ShouldProcess($file.Name, 'Quarantine unreferenced clinical file')) {
        $folder = [IO.Directory]::CreateDirectory($destination)
        if ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Unsafe quarantine directory." }
        [IO.File]::Move($file.FullName, (Join-Path $folder.FullName $file.Name))
    }
}
