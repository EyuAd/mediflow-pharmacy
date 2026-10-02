#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$InstallPath = "$env:ProgramFiles\MediFlow Server",
    [string]$DataPath = "$env:ProgramData\MediFlow",
    [switch]$ExpectClean
)

# Read-only checks. No restart, database mutation, certificate or firewall changes.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'secure-deployment.ps1')
$InstallPath = Assert-MediFlowDirectory $InstallPath
$DataPath = Assert-MediFlowDirectory $DataPath
$configuration = Get-Content -Raw -LiteralPath (Join-Path $InstallPath 'appsettings.Local.json') | ConvertFrom-Json
$checks = New-Object 'System.Collections.Generic.List[object]'
function Add-Check([string]$Name, [bool]$Passed, [string]$Detail) {
    $checks.Add([pscustomobject]@{ Check = $Name; Passed = $Passed; Detail = $Detail })
}

$service = Get-CimInstance Win32_Service -Filter "Name='MediFlowPharmacyServer'"
Add-Check 'Service running' ($service -and $service.State -eq 'Running') 'MediFlowPharmacyServer'
Add-Check 'Automatic startup configured' ($service -and $service.StartMode -eq 'Auto') 'A real Windows reboot must still be tested.'
$port = ([uri]$configuration.Urls.Replace('0.0.0.0', 'localhost')).Port
$https = $configuration.Urls.StartsWith('https://') -and $configuration.Network.RequireHttps
Add-Check 'HTTPS required' $https 'Plain HTTP must not be used for production.'
if ($https) {
    Add-Check 'Trusted HTTPS health check' (Wait-MediFlowHealth "https://localhost:$port") 'Certificate verification is enabled.'
}
$certificate = Get-ChildItem Cert:\LocalMachine\My | Where-Object Thumbprint -eq $configuration.Network.CertificateThumbprint | Select-Object -First 1
Add-Check 'Server certificate/private key' ($certificate -and $certificate.HasPrivateKey -and $certificate.NotAfter -gt (Get-Date).AddDays(30)) 'Renew before expiry; reinstall workstation trust after renewal.'
$rule = Get-NetFirewallRule -DisplayName 'MediFlow Pharmacy Server (Private LAN)' -ErrorAction SilentlyContinue
$remote = $rule | Get-NetFirewallAddressFilter
$rulePort = $rule | Get-NetFirewallPortFilter
Add-Check 'Private local-subnet firewall' ($rule -and $rule.Enabled -eq 'True' -and $rule.Action -eq 'Allow' -and $rule.Profile -eq 'Private' -and $remote.RemoteAddress -contains 'LocalSubnet' -and $rulePort.LocalPort -eq [string]$port) 'No router port forwarding or guest Wi-Fi access.'
$dbBlock = Get-NetFirewallRule -DisplayName 'MediFlow PostgreSQL local only' -ErrorAction SilentlyContinue
Add-Check 'Database LAN access blocked' ($dbBlock -and $dbBlock.Enabled -eq 'True' -and $dbBlock.Action -eq 'Block') 'Only the API talks to PostgreSQL.'
Add-Check 'Database local connection' ($configuration.Database.Host -in @('localhost', '127.0.0.1', '::1')) 'Workstations must not hold database credentials.'
Add-Check 'Protected cookie-key directory configured' ($configuration.Security.DataProtectionDirectory -eq (Join-Path $DataPath 'SessionKeys')) 'Keys are protected by Windows DPAPI and server directory permissions.'
$postgresServices = Get-CimInstance Win32_Service | Where-Object { $_.Name -like 'postgresql*' }
Add-Check 'PostgreSQL running/automatic' ([bool]($postgresServices | Where-Object { $_.State -eq 'Running' -and $_.StartMode -eq 'Auto' })) 'Confirm the intended PostgreSQL instance after a reboot.'

$backups = @(Get-ChildItem -LiteralPath $configuration.Backup.DirectoryPath -Filter '*.dump' -ErrorAction SilentlyContinue | Sort-Object LastWriteTimeUtc -Descending)
$validRecentBackup = $false
if ($backups.Count -gt 0) {
    $latest = $backups[0]
    $manifestPath = [IO.Path]::ChangeExtension($latest.FullName, '.json')
    if (Test-Path -LiteralPath $manifestPath) {
        $manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
        $validRecentBackup = (Get-FileHash -LiteralPath $latest.FullName -Algorithm SHA256).Hash.ToLowerInvariant() -eq $manifest.sha256 -and $latest.LastWriteTimeUtc -gt (Get-Date).ToUniversalTime().AddHours(-36)
    }
}
Add-Check 'Recent backup checksum' $validRecentBackup 'Create/verify a backup if absent. A checksum is not a restore drill.'

$psql = Join-Path $configuration.Backup.PostgreSqlBinPath 'psql.exe'
$previousPassword = $env:PGPASSWORD
try {
    $env:PGPASSWORD = [string]$configuration.Database.Password
    $result = & $psql -X --no-password --tuples-only --no-align --host $configuration.Database.Host --port $configuration.Database.Port --username $configuration.Database.Username --dbname $configuration.Database.Name --command 'SELECT rolsuper FROM pg_roles WHERE rolname = current_user' 2>$null
    Add-Check 'Application database role is not superuser' ($LASTEXITCODE -eq 0 -and ($result | Out-String).Trim() -eq 'f') 'Use a dedicated application database role.'
    if ($ExpectClean) {
        $result = & $psql -X --no-password --tuples-only --no-align --host $configuration.Database.Host --port $configuration.Database.Port --username $configuration.Database.Username --dbname $configuration.Database.Name --command 'SELECT (SELECT count(*) FROM medicines)+(SELECT count(*) FROM medicine_categories)+(SELECT count(*) FROM suppliers)+(SELECT count(*) FROM purchases)+(SELECT count(*) FROM medicine_batches)+(SELECT count(*) FROM patients)+(SELECT count(*) FROM prescriptions)+(SELECT count(*) FROM sales)+(SELECT count(*) FROM stock_movements)' 2>$null
        Add-Check 'No demo business records' ($LASTEXITCODE -eq 0 -and ($result | Out-String).Trim() -eq '0') 'Run only before creating the real catalogue/opening stock; existing records are never deleted.'
    }
} finally { $env:PGPASSWORD = $previousPassword }

$checks | Format-Table -AutoSize -Wrap
Write-Host "Workstation address: $($configuration.Network.ServerUrl)"
Write-Host 'Still required: client LAN/scanner/printer workflow, reboot observation, actual restore drill and staff sign-off. See the separate MediFlow-Setup-Backup-and-Update-Guide.pdf.'
if ($checks | Where-Object { -not $_.Passed }) { throw 'One or more server checks failed. Resolve them before live use.' }
