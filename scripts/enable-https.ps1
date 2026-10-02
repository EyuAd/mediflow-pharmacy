#Requires -RunAsAdministrator
[CmdletBinding()]
param([string]$InstallPath = "$env:ProgramFiles\MediFlow Server", [string]$DataPath = "$env:ProgramData\MediFlow", [string]$ServerAddress)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'secure-deployment.ps1')
$InstallPath = Assert-MediFlowDirectory $InstallPath
$DataPath = Assert-MediFlowDirectory $DataPath
$configPath = Join-Path $InstallPath 'appsettings.Local.json'
$configuration = Get-Content -Raw -LiteralPath $configPath | ConvertFrom-Json
$port = ([uri]$configuration.Urls.Replace('0.0.0.0', 'localhost')).Port
if ($configuration.PSObject.Properties['Kestrel'] -and $configuration.Kestrel.PSObject.Properties['Endpoints']) {
    throw 'This installation has custom Kestrel endpoints. Configure its certificate through your network administrator.'
}
$backup = Join-Path $DataPath ('Configuration-before-https-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json')
Copy-Item -LiteralPath $configPath -Destination $backup
$secured = Initialize-MediFlowHttps -Configuration $configuration -DataPath $DataPath -Port $port -ServerAddress $ServerAddress
$secured | Add-Member -NotePropertyName 'Security' -NotePropertyValue @{ DataProtectionDirectory = (Join-Path $DataPath 'SessionKeys') } -Force
Stop-Service MediFlowPharmacyServer
(Get-Service MediFlowPharmacyServer).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
try {
    $secured | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $configPath -Encoding UTF8
    & icacls.exe $configPath /inheritance:r /grant:r '*S-1-5-18:(R)' '*S-1-5-32-544:(F)' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not protect HTTPS configuration.' }
    Set-MediFlowFirewall -Port $port
    Start-Service MediFlowPharmacyServer
    if (-not (Wait-MediFlowHealth "https://localhost:$port")) { throw ("HTTPS health check failed: " + $script:MediFlowHealthFailure) }
} catch {
    $setupFailure = $_.Exception.Message
    Stop-Service MediFlowPharmacyServer -ErrorAction SilentlyContinue
    Copy-Item -LiteralPath $backup -Destination $configPath -Force
    Start-Service MediFlowPharmacyServer
    throw ("HTTPS setup failed; the previous server configuration was restored. " + $setupFailure)
}
Write-Host "HTTPS enabled: $($secured.Network.ServerUrl)" -ForegroundColor Green
Write-Host "Workstation setup files: $(Join-Path $DataPath 'ClientSetup')"
Write-Host "Certificate thumbprint: $($secured.Network.CertificateThumbprint)"
