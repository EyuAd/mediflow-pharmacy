#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$InstallPath = "$env:ProgramFiles\MediFlow Server",
    [string]$DataPath = "$env:ProgramData\MediFlow",
    [ValidateRange(1024, 65535)]
    [int]$Port = 5080,
    [string]$PostgreSqlBinPath = 'C:\Program Files\PostgreSQL\18\bin',
    [ValidatePattern('^[a-z][a-z0-9_]{0,62}$')][string]$DatabaseName = 'mediflow_production',
    [ValidatePattern('^[a-z][a-z0-9_]{0,62}$')][string]$DatabaseUsername = 'mediflow_production_app',
    [string]$ServerAddress,
    [switch]$Repair
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'secure-deployment.ps1')
$InstallPath = Assert-MediFlowDirectory $InstallPath
$DataPath = Assert-MediFlowDirectory $DataPath

$serviceName = 'MediFlowPharmacyServer'
$serviceDisplayName = 'MediFlow Pharmacy Server'
$packageApplication = Join-Path $PSScriptRoot 'app'
$packageExecutable = Join-Path $packageApplication 'MediFlow.Api.exe'
$installedExecutable = Join-Path $InstallPath 'MediFlow.Api.exe'
$localConfigurationPath = Join-Path $InstallPath 'appsettings.Local.json'

function ConvertFrom-SecureValue {
    param([Security.SecureString]$Value)
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Value)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
}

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
        $commandOutput = & $FilePath @Arguments 2>$null
        $commandExitCode = $LASTEXITCODE
        return [pscustomobject]@{
            ExitCode = $commandExitCode
            Output = $commandOutput
        }
    }
    finally {
        $ErrorActionPreference = $previousErrorActionPreference
        if ($PSVersionTable.PSVersion.Major -ge 7) {
            $PSNativeCommandUseErrorActionPreference = $previousNativeErrorPreference
        }
    }
}

function Test-DatabaseConnection {
    param([string]$Password)
    $env:PGPASSWORD = $Password
    try {
        $result = Invoke-PostgreSqlTool $psqlPath @('--host=localhost', '--port=5432', "--username=$DatabaseUsername", "--dbname=$DatabaseName", '--no-password', '--tuples-only', '--command=SELECT 1')
        return $result.ExitCode -eq 0
    }
    finally {
        Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
    }
}

if (-not (Test-Path -LiteralPath $packageExecutable)) {
    throw "The application package is incomplete. Expected $packageExecutable."
}
$existingService = Get-Service -Name $serviceName -ErrorAction SilentlyContinue
if ($existingService -and -not $Repair) {
    throw 'MediFlow is already installed. Use Update-MediFlowServer.ps1 instead.'
}
if (-not $existingService -and $Repair) {
    throw 'The MediFlow Windows service was not found. Run the installer without -Repair.'
}
if ($existingService) {
    Stop-Service -Name $serviceName -Force -ErrorAction SilentlyContinue
    Write-Host 'Repairing the existing MediFlow Windows service installation.'
    if (Test-Path -LiteralPath $localConfigurationPath) {
        $previousConfiguration = Get-Content -Raw -LiteralPath $localConfigurationPath | ConvertFrom-Json
        if (-not $PSBoundParameters.ContainsKey('DatabaseName')) { $DatabaseName = $previousConfiguration.Database.Name }
        if (-not $PSBoundParameters.ContainsKey('DatabaseUsername')) { $DatabaseUsername = $previousConfiguration.Database.Username }
        if (-not $PSBoundParameters.ContainsKey('Port')) { $Port = ([uri]$previousConfiguration.Urls.Replace('0.0.0.0', 'localhost')).Port }
        if (-not $PSBoundParameters.ContainsKey('PostgreSqlBinPath')) { $PostgreSqlBinPath = $previousConfiguration.Backup.PostgreSqlBinPath }
        if ($DatabaseName -notmatch '^[a-z][a-z0-9_]{0,62}$' -or $DatabaseUsername -notmatch '^[a-z][a-z0-9_]{0,62}$') { throw 'The saved database identifiers are invalid.' }
    }
}

$psqlPath = Join-Path $PostgreSqlBinPath 'psql.exe'
$createdbPath = Join-Path $PostgreSqlBinPath 'createdb.exe'
if (-not (Test-Path -LiteralPath $psqlPath) -or -not (Test-Path -LiteralPath $createdbPath)) {
    throw "PostgreSQL 18 was not found at $PostgreSqlBinPath. Install PostgreSQL first or supply -PostgreSqlBinPath."
}

New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $DataPath 'Backups') -Force | Out-Null
Copy-Item -Path (Join-Path $packageApplication '*') -Destination $InstallPath -Recurse -Force
& icacls.exe $DataPath /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)(F)' '*S-1-5-32-544:(OI)(CI)(F)' | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not protect the MediFlow data directory.' }

$databasePassword = ConvertFrom-SecureValue (Read-Host "Create or enter the $DatabaseUsername database password" -AsSecureString)
if ([string]::IsNullOrWhiteSpace($databasePassword)) { throw 'The database password cannot be empty.' }
if ($databasePassword.Contains("`r") -or $databasePassword.Contains("`n") -or $databasePassword.Contains([char]0)) {
    throw 'The database password cannot contain line breaks or null characters.'
}

if (-not (Test-DatabaseConnection $databasePassword)) {
    Write-Host 'The application database is not ready. PostgreSQL administrator access is required once to create it.'
    $postgresPassword = ConvertFrom-SecureValue (Read-Host 'Enter the PostgreSQL postgres administrator password' -AsSecureString)
    $roleSqlPath = Join-Path $DataPath ("provision-{0}.sql" -f [guid]::NewGuid().ToString('N'))
    $escapedDatabasePassword = $databasePassword.Replace("'", "''")
    $roleSql = "DO `$`$ BEGIN IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = '$DatabaseUsername') THEN CREATE ROLE $DatabaseUsername LOGIN; END IF; END `$`$;`r`nALTER ROLE $DatabaseUsername WITH LOGIN PASSWORD '$escapedDatabasePassword';"
    $roleSql | Set-Content -LiteralPath $roleSqlPath -Encoding UTF8
    & icacls.exe $roleSqlPath /inheritance:r /grant:r '*S-1-5-18:(R)' '*S-1-5-32-544:(F)' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not protect the temporary database setup file.' }
    try {
        $env:PGPASSWORD = $postgresPassword
        $existingDatabase = Invoke-PostgreSqlTool $psqlPath @('--host=localhost', '--port=5432', '--username=postgres', '--dbname=postgres', '--no-password', '--tuples-only', '--no-align', "--command=SELECT 1 FROM pg_database WHERE datname = '$DatabaseName'")
        if ($existingDatabase.ExitCode -ne 0) { throw 'Could not inspect PostgreSQL.' }
        if (($existingDatabase.Output | Out-String).Trim() -eq '1' -and -not $Repair) {
            throw 'The selected database already exists and its supplied application password did not work. Use a new database name or correct the password; existing credentials were not changed.'
        }
        $roleResult = Invoke-PostgreSqlTool $psqlPath @('--host=localhost', '--port=5432', '--username=postgres', '--dbname=postgres', '--no-password', "--file=$roleSqlPath")
        if ($roleResult.ExitCode -ne 0) { throw 'PostgreSQL administrator authentication or role setup failed.' }

        $databaseResult = Invoke-PostgreSqlTool $psqlPath @('--host=localhost', '--port=5432', '--username=postgres', '--dbname=postgres', '--no-password', '--tuples-only', '--no-align', "--command=SELECT 1 FROM pg_database WHERE datname = '$DatabaseName'")
        if ($databaseResult.ExitCode -ne 0) { throw 'Could not inspect the PostgreSQL databases.' }
        if (($databaseResult.Output | Out-String).Trim() -ne '1') {
            $createResult = Invoke-PostgreSqlTool $createdbPath @('--host=localhost', '--port=5432', '--username=postgres', "--owner=$DatabaseUsername", $DatabaseName)
            if ($createResult.ExitCode -ne 0) { throw 'Could not create the mediflow database.' }
        }
        $ownerResult = Invoke-PostgreSqlTool $psqlPath @('--host=localhost', '--port=5432', '--username=postgres', '--dbname=postgres', '--no-password', "--command=ALTER DATABASE $DatabaseName OWNER TO $DatabaseUsername")
        if ($ownerResult.ExitCode -ne 0) { throw 'Could not assign the mediflow database owner.' }
    }
    finally {
        Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $roleSqlPath -Force -ErrorAction SilentlyContinue
        $postgresPassword = $null
        $escapedDatabasePassword = $null
        $roleSql = $null
    }

    if (-not (Test-DatabaseConnection $databasePassword)) {
        throw 'The mediflow database could not be prepared.'
    }
}

if (-not $Repair) {
    $env:PGPASSWORD = $databasePassword
    try {
        # Refuse a demo or used database; never delete its business records.
        $tables = Invoke-PostgreSqlTool $psqlPath @('--host=localhost', '--port=5432', "--username=$DatabaseUsername", "--dbname=$DatabaseName", '--no-password', '--tuples-only', '--no-align', "--command=SELECT table_name FROM information_schema.tables WHERE table_schema='public' AND table_name IN ('medicines','medicine_categories','suppliers','purchases','medicine_batches','patients','prescriptions','sales','stock_movements','users')")
        if ($tables.ExitCode -ne 0) { throw 'Could not check whether the production database is clean.' }
        foreach ($table in $tables.Output) {
            $table = ([string]$table).Trim()
            if (-not $table) { continue }
            $check = Invoke-PostgreSqlTool $psqlPath @('--host=localhost', '--port=5432', "--username=$DatabaseUsername", "--dbname=$DatabaseName", '--no-password', '--tuples-only', '--no-align', "--command=SELECT EXISTS(SELECT 1 FROM $table)")
            if ($check.ExitCode -ne 0 -or ($check.Output | Out-String).Trim() -eq 't') {
                throw 'Production installation requires an empty database. Select a new database name; existing records were not changed.'
            }
        }
    } finally { Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue }
}

$configuration = [pscustomobject][ordered]@{
    Database = [ordered]@{
        Host = 'localhost'
        Port = 5432
        Name = $DatabaseName
        Username = $DatabaseUsername
        Password = $databasePassword
    }
    Urls = "https://0.0.0.0:$Port"
    Security = @{ DataProtectionDirectory = (Join-Path $DataPath 'SessionKeys') }
    Backup = [ordered]@{
        DirectoryPath = (Join-Path $DataPath 'Backups')
        PostgreSqlBinPath = $PostgreSqlBinPath
    }
}
$configuration = Initialize-MediFlowHttps -Configuration $configuration -DataPath $DataPath -Port $Port -ServerAddress $ServerAddress
$configuration | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $localConfigurationPath -Encoding UTF8
& icacls.exe $localConfigurationPath /inheritance:r /grant:r '*S-1-5-18:(R)' '*S-1-5-32-544:(F)' | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not protect the local configuration file.' }

$env:ASPNETCORE_ENVIRONMENT = 'Production'
Push-Location $InstallPath
try {
    & $installedExecutable --migrate
    if ($LASTEXITCODE -ne 0) { throw 'Database migration failed.' }

    $administratorListing = & $installedExecutable --list-admins
    if ($LASTEXITCODE -ne 0) { throw 'Could not list the MediFlow administrators.' }
    $administratorListing | ForEach-Object { Write-Host $_ }
    $hasAdministrator = $administratorListing -notcontains 'No MediFlow administrator accounts exist yet.'
    if (-not $hasAdministrator) {
        Write-Host 'Create the first MediFlow application administrator.'
        $env:BootstrapAdmin__Username = Read-Host 'New administrator username'
        $env:BootstrapAdmin__FullName = Read-Host 'Administrator full name'
        $env:BootstrapAdmin__Password = ConvertFrom-SecureValue (Read-Host 'New administrator password (minimum 12 characters)' -AsSecureString)
        & $installedExecutable --bootstrap-admin
        if ($LASTEXITCODE -ne 0) { throw 'Administrator bootstrap failed.' }
    }
    else {
        $recoveryUsername = Read-Host 'To reset a listed administrator, enter its username; otherwise press Enter'
        if (-not [string]::IsNullOrWhiteSpace($recoveryUsername)) {
            $env:RecoveryAdmin__Username = $recoveryUsername
            $env:RecoveryAdmin__Password = ConvertFrom-SecureValue (Read-Host 'New administrator password (minimum 12 characters)' -AsSecureString)
            & $installedExecutable --reset-admin-password
            if ($LASTEXITCODE -ne 0) { throw 'Administrator password recovery failed.' }
        }
    }
}
finally {
    Pop-Location
    Remove-Item Env:\BootstrapAdmin__Username -ErrorAction SilentlyContinue
    Remove-Item Env:\BootstrapAdmin__FullName -ErrorAction SilentlyContinue
    Remove-Item Env:\BootstrapAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:\RecoveryAdmin__Username -ErrorAction SilentlyContinue
    Remove-Item Env:\RecoveryAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    $databasePassword = $null
}

$binaryPath = '"{0}"' -f $installedExecutable
if (-not $existingService) {
    New-Service -Name $serviceName -BinaryPathName $binaryPath -DisplayName $serviceDisplayName -Description 'Hosts the MediFlow pharmacy management system on the local pharmacy network.' -StartupType Automatic | Out-Null
}
else {
    & sc.exe config $serviceName 'binPath=' $binaryPath 'start=' 'auto' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not repair the MediFlow service configuration.' }
}
& sc.exe failure $serviceName 'reset=' 86400 'actions=' 'restart/5000/restart/15000/restart/60000' | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not configure automatic service recovery.' }
& sc.exe failureflag $serviceName 1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not enable service recovery after startup failures.' }

Set-MediFlowFirewall -Port $Port

Start-Service -Name $serviceName
if (-not (Wait-MediFlowHealth "https://localhost:$Port")) { throw 'The MediFlow HTTPS health check failed.' }

Write-Host 'MediFlow installation completed successfully.' -ForegroundColor Green
Write-Host "On this computer: https://localhost:$Port"
Write-Host "On pharmacy computers: $($configuration.Network.ServerUrl)"
Write-Host "Workstation setup files: $(Join-Path $DataPath 'ClientSetup')"
Write-Host "Certificate thumbprint: $($configuration.Network.CertificateThumbprint)"
