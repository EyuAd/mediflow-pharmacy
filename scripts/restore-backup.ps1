#Requires -RunAsAdministrator
param(
    [Parameter(Mandatory = $true)] [string] $BackupPath,
    [Parameter(Mandatory = $true)] [string] $Database,
    [string] $HostName = "localhost",
    [int] $Port = 5432,
    [Parameter(Mandatory = $true)] [string] $Username,
    [string] $PostgreSqlBinPath = "C:\Program Files\PostgreSQL\18\bin",
    [string] $InstallPath = "$env:ProgramFiles\MediFlow Server",
    [string] $DataPath = "$env:ProgramData\MediFlow"
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot 'secure-deployment.ps1')
$InstallPath = Assert-MediFlowDirectory $InstallPath
$DataPath = Assert-MediFlowDirectory $DataPath
if ($HostName -notin @('localhost', '127.0.0.1', '::1')) { throw 'Run recovery on the MediFlow server against its local database.' }
$configurationPath = Join-Path $InstallPath 'appsettings.Local.json'
if (-not (Test-Path -LiteralPath $configurationPath)) { throw 'The installed server configuration was not found.' }
$configuration = Get-Content -Raw -LiteralPath $configurationPath | ConvertFrom-Json
if ($configuration.Database.Name -cne $Database -or $configuration.Database.Username -cne $Username -or $configuration.Database.Port -ne $Port) {
    throw 'The recovery target must match the installed MediFlow database. No records were changed.'
}
$sessionDirectory = Assert-MediFlowDirectory (Join-Path $DataPath 'SessionKeys')
if (-not $configuration.Security -or $configuration.Security.DataProtectionDirectory -ne $sessionDirectory) {
    throw 'Enable the current HTTPS/session security configuration before restoring this installation.'
}
$service = Get-Service -Name 'MediFlowPharmacyServer' -ErrorAction Stop
if ($service.Status -ne 'Stopped') { throw 'Stop MediFlowPharmacyServer before restoring. No records were changed.' }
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
    & $pgRestore --list $safetyBackup | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'The safety backup is unreadable. The restore was not started.' }
    @{ sha256 = (Get-FileHash -LiteralPath $safetyBackup -Algorithm SHA256).Hash.ToLowerInvariant(); fileName = (Split-Path -Leaf $safetyBackup); createdAtUtc = (Get-Date).ToUniversalTime().ToString('o'); purpose = 'Pre-restore safety backup' } |
        ConvertTo-Json | Set-Content -LiteralPath ([IO.Path]::ChangeExtension($safetyBackup, '.json')) -Encoding UTF8

    # Old database versions can otherwise revive cookies issued before a password
    # reset. Retire the cookie keys as well as stopping all application writes.
    if (Test-Path -LiteralPath $sessionDirectory) {
        $retiredKeys = Assert-MediFlowDirectory (Join-Path $DataPath ("RevokedSessionKeys-$timestamp-" + [guid]::NewGuid().ToString('N')))
        if (-not $retiredKeys.StartsWith($DataPath + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid session recovery path.' }
        Move-Item -LiteralPath $sessionDirectory -Destination $retiredKeys
    }
    Write-Host "Restoring the verified backup in a single transaction..."
    & $pgRestore --clean --if-exists --no-owner --no-privileges --single-transaction --exit-on-error --host $HostName --port $Port --username $Username --dbname $Database $resolvedBackup
    if ($LASTEXITCODE -ne 0) { throw "Restore failed. The pre-restore safety backup is $safetyBackup" }

    Write-Host 'Restore completed. Follow the recovery checks in the separate MediFlow-Setup-Backup-and-Update-Guide.pdf before reopening.'
    Write-Host "Pre-restore safety backup: $safetyBackup"
    Write-Host 'All browser sessions have been revoked. Do not reuse the retired session key directory.'
}
finally {
    Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
    if ($passwordPointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer) }
}
