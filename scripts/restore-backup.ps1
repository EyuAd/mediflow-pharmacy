param(
    [Parameter(Mandatory = $true)] [string] $BackupPath,
    [Parameter(Mandatory = $true)] [string] $Database,
    [string] $HostName = "localhost",
    [int] $Port = 5432,
    [Parameter(Mandatory = $true)] [string] $Username,
    [string] $PostgreSqlBinPath = "C:\Program Files\PostgreSQL\18\bin"
)

$ErrorActionPreference = "Stop"
$resolvedBackup = (Resolve-Path -LiteralPath $BackupPath).Path
$manifestPath = [System.IO.Path]::ChangeExtension($resolvedBackup, ".json")
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw "The backup manifest is missing: $manifestPath"
}

$manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
$actualHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $resolvedBackup).Hash.ToLowerInvariant()
if ($actualHash -ne [string]$manifest.sha256) {
    throw "Checksum verification failed. The selected backup must not be restored."
}

$pgDump = Join-Path $PostgreSqlBinPath "pg_dump.exe"
$pgRestore = Join-Path $PostgreSqlBinPath "pg_restore.exe"
if (-not (Test-Path -LiteralPath $pgDump) -or -not (Test-Path -LiteralPath $pgRestore)) {
    throw "PostgreSQL backup tools were not found in $PostgreSqlBinPath"
}

& $pgRestore --list $resolvedBackup | Out-Null
if ($LASTEXITCODE -ne 0) { throw "PostgreSQL could not read the selected backup." }

Write-Host "MediFlow must be stopped and all workstation users must be signed out."
$confirmation = Read-Host "Type RESTORE $Database to continue"
if ($confirmation -cne "RESTORE $Database") { throw "Restore cancelled because the confirmation text did not match." }

$securePassword = Read-Host "PostgreSQL password for $Username" -AsSecureString
$passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
try {
    $env:PGPASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
    $safetyDirectory = Join-Path (Split-Path -Parent $resolvedBackup) "pre-restore"
    New-Item -ItemType Directory -Path $safetyDirectory -Force | Out-Null
    $timestamp = (Get-Date).ToUniversalTime().ToString("yyyyMMdd_HHmmssZ")
    $safetyBackup = Join-Path $safetyDirectory "mediflow_pre_restore_$timestamp.dump"

    Write-Host "Creating a safety backup of the current database..."
    & $pgDump --format=custom --no-owner --no-privileges --host $HostName --port $Port --username $Username --dbname $Database --file $safetyBackup
    if ($LASTEXITCODE -ne 0) { throw "Safety backup failed. The restore was not started." }

    Write-Host "Restoring the verified backup..."
    & $pgRestore --clean --if-exists --no-owner --no-privileges --exit-on-error --host $HostName --port $Port --username $Username --dbname $Database $resolvedBackup
    if ($LASTEXITCODE -ne 0) { throw "Restore failed. The pre-restore safety backup is $safetyBackup" }

    Write-Host "Restore completed. Start MediFlow and perform the recovery checks in docs/backup-recovery.md."
    Write-Host "Pre-restore safety backup: $safetyBackup"
}
finally {
    Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
    if ($passwordPointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer) }
}
