#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$InstallPath = "$env:ProgramFiles\MediFlow Server",
    [string]$DataPath = "$env:ProgramData\MediFlow"
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'secure-deployment.ps1')
$InstallPath = Assert-MediFlowDirectory $InstallPath
$DataPath = Assert-MediFlowDirectory $DataPath

$serviceName = 'MediFlowPharmacyServer'
$packageApplication = Join-Path $PSScriptRoot 'app'
$packageExecutable = Join-Path $packageApplication 'MediFlow.Api.exe'
$installedExecutable = Join-Path $InstallPath 'MediFlow.Api.exe'
$configurationPath = Join-Path $InstallPath 'appsettings.Local.json'
$rollbackArchive = Join-Path $DataPath ("PreviousApp-{0}.zip" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))
$configurationBackup = Join-Path $DataPath ("PreviousConfiguration-{0}.json" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))

function Invoke-PostgreSqlTool {
    param(
        [string]$FilePath,
        [string[]]$Arguments
    )

    $previousErrorActionPreference = $ErrorActionPreference
    $previousNativeErrorPreference = $null
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        $previousNativeErrorPreference = $PSNativeCommandUseErrorActionPreference
    }

    try {
        $ErrorActionPreference = 'Continue'
        if ($PSVersionTable.PSVersion.Major -ge 7) {
            $PSNativeCommandUseErrorActionPreference = $false
        }
        & $FilePath @Arguments 2>$null | Out-Null
        return $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorActionPreference
        if ($PSVersionTable.PSVersion.Major -ge 7) {
            $PSNativeCommandUseErrorActionPreference = $previousNativeErrorPreference
        }
    }
}

if (-not (Test-Path -LiteralPath $packageExecutable)) { throw 'The update package is incomplete.' }
if (-not (Test-Path -LiteralPath $installedExecutable) -or -not (Test-Path -LiteralPath $configurationPath)) {
    throw 'A valid MediFlow installation was not found. Run the installer first.'
}
if (-not (Get-Service -Name $serviceName -ErrorAction SilentlyContinue)) { throw 'The MediFlow Windows service was not found.' }

$configuration = Get-Content -Raw -LiteralPath $configurationPath | ConvertFrom-Json
$port = [int](([uri]$configuration.Urls.Replace('0.0.0.0', 'localhost')).Port)
if (-not $configuration.Urls.StartsWith('https://') -or -not $configuration.PSObject.Properties['Network'] -or -not $configuration.Network.RequireHttps) {
    throw 'Enable HTTPS before this security update: run Enable-MediFlowHttps.ps1 from this package, then run the updater again.'
}
$postgresBin = [string]$configuration.Backup.PostgreSqlBinPath
$pgDump = Join-Path $postgresBin 'pg_dump.exe'
$pgRestore = Join-Path $postgresBin 'pg_restore.exe'
if (-not (Test-Path -LiteralPath $pgDump) -or -not (Test-Path -LiteralPath $pgRestore)) {
    throw 'PostgreSQL backup tools were not found. The update was stopped before changing the application.'
}

$updateBackupDirectory = Join-Path $DataPath 'UpdateBackups'
New-Item -ItemType Directory -Path $updateBackupDirectory -Force | Out-Null
$databaseBackup = Join-Path $updateBackupDirectory ("mediflow-before-update-{0}.dump" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))

$env:PGPASSWORD = [string]$configuration.Database.Password
try {
    $dumpExitCode = Invoke-PostgreSqlTool $pgDump @('--format=custom', '--no-owner', '--no-privileges', "--file=$databaseBackup", "--host=$($configuration.Database.Host)", "--port=$($configuration.Database.Port)", "--username=$($configuration.Database.Username)", [string]$configuration.Database.Name)
    if ($dumpExitCode -ne 0) { throw 'The pre-update database backup failed. No application files were changed.' }
    $verifyExitCode = Invoke-PostgreSqlTool $pgRestore @('--list', $databaseBackup)
    if ($verifyExitCode -ne 0) { throw 'The pre-update database backup could not be verified. No application files were changed.' }
    # The recovery tool requires the matching manifest, including for update backups.
    @{
        sha256 = (Get-FileHash -LiteralPath $databaseBackup -Algorithm SHA256).Hash.ToLowerInvariant()
        fileName = (Split-Path -Leaf $databaseBackup)
        createdAtUtc = (Get-Date).ToUniversalTime().ToString('o')
        purpose = 'Pre-update safety backup'
    } | ConvertTo-Json | Set-Content -LiteralPath ([IO.Path]::ChangeExtension($databaseBackup, '.json')) -Encoding UTF8
}
finally {
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
}

New-Item -ItemType Directory -Path $DataPath -Force | Out-Null
Copy-Item -LiteralPath $configurationPath -Destination $configurationBackup -Force
if (-not (Test-Path -LiteralPath $configurationBackup)) {
    throw 'The configuration backup could not be verified. No application files were changed.'
}

$rollbackVerified = $false
$applicationFilesChanged = $false
try {
    Stop-Service -Name $serviceName -ErrorAction Stop
    (Get-Service -Name $serviceName).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
    # Windows keeps application DLLs open while the service runs. Archive only after it stops.
    Compress-Archive -Path (Join-Path $InstallPath '*') -DestinationPath $rollbackArchive -CompressionLevel Optimal -ErrorAction Stop
    if (-not (Test-Path -LiteralPath $rollbackArchive) -or (Get-Item -LiteralPath $rollbackArchive).Length -eq 0) {
        throw 'The application rollback archive could not be verified.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($rollbackArchive)
    try {
        if ($null -eq $archive.GetEntry('MediFlow.Api.exe') -or $null -eq $archive.GetEntry('appsettings.Local.json')) {
            throw 'The application rollback archive is missing required files.'
        }
    }
    finally {
        $archive.Dispose()
    }
    $rollbackVerified = $true

    $applicationFilesChanged = $true
    $null = Assert-MediFlowDirectory $InstallPath
    Get-ChildItem -LiteralPath $InstallPath -Force |
        Where-Object { $_.Name -ne 'appsettings.Local.json' } |
        Remove-Item -Recurse -Force
    Copy-Item -Path (Join-Path $packageApplication '*') -Destination $InstallPath -Recurse -Force

    $env:ASPNETCORE_ENVIRONMENT = 'Production'
    Push-Location $InstallPath
    try {
        & $installedExecutable --migrate
        if ($LASTEXITCODE -ne 0) { throw 'Database migration failed.' }
    }
    finally {
        Pop-Location
    }

    Start-Service -Name $serviceName
    if (-not (Wait-MediFlowHealth "https://localhost:$port")) { throw 'The updated service did not pass its HTTPS health check.' }
}
catch {
    $updateError = $_.Exception.Message
    if ($applicationFilesChanged -and $rollbackVerified) {
        Stop-Service -Name $serviceName -ErrorAction SilentlyContinue
        (Get-Service -Name $serviceName).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
        $null = Assert-MediFlowDirectory $InstallPath
        Get-ChildItem -LiteralPath $InstallPath -Force | Remove-Item -Recurse -Force
        Expand-Archive -LiteralPath $rollbackArchive -DestinationPath $InstallPath -Force
        if (-not (Test-Path -LiteralPath $configurationPath) -and (Test-Path -LiteralPath $configurationBackup)) {
            Copy-Item -LiteralPath $configurationBackup -Destination $configurationPath -Force
        }
        Start-Service -Name $serviceName
        throw "Update failed and the previous application files were restored. Database backup: $databaseBackup. Error: $updateError"
    }

    if (-not (Test-Path -LiteralPath $configurationPath) -and (Test-Path -LiteralPath $configurationBackup)) {
        Copy-Item -LiteralPath $configurationBackup -Destination $configurationPath -Force
    }
    if ((Test-Path -LiteralPath $installedExecutable) -and (Test-Path -LiteralPath $configurationPath) -and
        (Get-Service -Name $serviceName).Status -ne 'Running') {
        Start-Service -Name $serviceName -ErrorAction SilentlyContinue
    }
    throw "Update stopped before changing application files. The previous service was restarted. Database backup: $databaseBackup. Error: $updateError"
}
finally {
    Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
}

Write-Host 'MediFlow was updated successfully.' -ForegroundColor Green
Write-Host "Database safety backup: $databaseBackup"
Write-Host "Previous application archive: $rollbackArchive"
