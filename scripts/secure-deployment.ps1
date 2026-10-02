# Shared by the installer, updater and HTTPS configuration command.
function Assert-MediFlowDirectory {
    param([string]$Path)
    $resolved = [IO.Path]::GetFullPath($Path).TrimEnd('\')
    if ($resolved -eq [IO.Path]::GetPathRoot($resolved).TrimEnd('\') -or
        $resolved -eq $env:USERPROFILE -or $resolved -eq $env:ProgramFiles -or $resolved -eq $env:ProgramData) {
        throw 'Use a dedicated MediFlow directory, not a drive root or a system/user directory.'
    }
    $ancestor = $resolved
    while ($ancestor) {
        if ((Test-Path -LiteralPath $ancestor) -and
            ((Get-Item -LiteralPath $ancestor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw 'MediFlow installation/data paths cannot pass through directory links.'
        }
        $ancestor = Split-Path -Parent $ancestor
    }
    return $resolved
}

function Initialize-MediFlowHttps {
    param([psobject]$Configuration, [string]$DataPath, [int]$Port, [string]$ServerAddress)
    if ([string]::IsNullOrWhiteSpace($ServerAddress)) { $ServerAddress = $env:COMPUTERNAME }
    $address = $null
    if (-not [Net.IPAddress]::TryParse($ServerAddress, [ref]$address) -and
        $ServerAddress -notmatch '^[a-zA-Z0-9][a-zA-Z0-9.-]{0,252}$') { throw 'Use a Windows computer name or fixed LAN IP address.' }
    $names = @('localhost', $env:COMPUTERNAME, $ServerAddress) | Select-Object -Unique
    $san = @('IPAddress=127.0.0.1', 'IPAddress=::1')
    foreach ($name in $names) {
        $ip = $null
        if ([Net.IPAddress]::TryParse($name, [ref]$ip)) { $san += "IPAddress=$name" }
        else { $san += "DNS=$name" }
    }
    $subject = 'MediFlow-' + $env:COMPUTERNAME + '-' + [guid]::NewGuid().ToString('N')
    $certificate = New-SelfSignedCertificate -Type Custom -Subject "CN=$subject" -FriendlyName 'MediFlow private LAN server' -CertStoreLocation 'Cert:\LocalMachine\My' -KeyAlgorithm RSA -KeyLength 2048 -KeyExportPolicy NonExportable -KeyUsage DigitalSignature,KeyEncipherment -NotAfter (Get-Date).AddYears(2) -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.1', ('2.5.29.17={text}' + ($san -join '&')))
    $clientDirectory = Join-Path $DataPath 'ClientSetup'
    New-Item -ItemType Directory -Path $clientDirectory -Force | Out-Null
    $publicPath = Join-Path $clientDirectory 'MediFlow-Server.cer'
    Export-Certificate -Cert $certificate -FilePath $publicPath -Force | Out-Null
    Import-Certificate -FilePath $publicPath -CertStoreLocation 'Cert:\LocalMachine\Root' | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-workstation.ps1') -Destination (Join-Path $clientDirectory 'Install-MediFlowWorkstation.ps1') -Force
    $urlAddress = $ServerAddress
    if ($address -and $address.AddressFamily -eq [Net.Sockets.AddressFamily]::InterNetworkV6) { $urlAddress = "[$ServerAddress]" }
    $url = "https://${urlAddress}:$Port"
    $Configuration | Add-Member -NotePropertyName 'Urls' -NotePropertyValue "https://0.0.0.0:$Port" -Force
    $Configuration | Add-Member -NotePropertyName 'Network' -NotePropertyValue ([pscustomobject]@{ RequireHttps = $true; ServerUrl = $url; CertificateThumbprint = $certificate.Thumbprint; CertificateExpires = $certificate.NotAfter.ToUniversalTime().ToString('o') }) -Force
    $Configuration | Add-Member -NotePropertyName 'AllowedHosts' -NotePropertyValue ($names -join ';') -Force
    $Configuration | Add-Member -NotePropertyName 'Kestrel' -NotePropertyValue ([pscustomobject]@{ Certificates = @{ Default = @{ Subject = $subject; Store = 'My'; Location = 'LocalMachine'; AllowInvalid = $false } } }) -Force
    @("MediFlow server: $url", "Certificate thumbprint: $($certificate.Thumbprint)", "Expires: $($certificate.NotAfter.ToString('yyyy-MM-dd'))", '', 'Copy this ClientSetup folder to each workstation using trusted media.', 'Run in PowerShell for the Windows user who will use MediFlow:', ".\Install-MediFlowWorkstation.ps1 -ExpectedThumbprint '$($certificate.Thumbprint)' -ServerUrl '$url'") | Set-Content -LiteralPath (Join-Path $clientDirectory 'SETUP.txt') -Encoding UTF8
    return $Configuration
}

function Set-MediFlowFirewall {
    param([int]$Port)
    $ruleName = 'MediFlow Pharmacy Server (Private LAN)'
    Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow -Profile Private -RemoteAddress LocalSubnet | Out-Null
    # PostgreSQL remains local to this computer. No workstation needs database access.
    if (-not (Get-NetFirewallRule -DisplayName 'MediFlow PostgreSQL local only' -ErrorAction SilentlyContinue)) {
        New-NetFirewallRule -DisplayName 'MediFlow PostgreSQL local only' -Direction Inbound -Protocol TCP -LocalPort 5432 -Action Block -Profile Any | Out-Null
    }
}

function Wait-MediFlowHealth {
    param([string]$Url)
    $script:MediFlowHealthFailure = $null
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try {
            # Prefer Windows curl's fresh TLS connection over legacy PowerShell's
            # request stack. Never use --insecure: name and trust must both validate.
            if ($curl) {
                $status = & $curl.Source --silent --show-error --max-time 2 --output NUL --write-out '%{http_code}' ($Url.TrimEnd('/') + '/api/health') 2>$null
                if ($LASTEXITCODE -eq 0 -and $status -eq '200') { return $true }
            }
            $response = Invoke-WebRequest -Uri ($Url.TrimEnd('/') + '/api/health') -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200) { return $true }
        } catch {
            $script:MediFlowHealthFailure = $_.Exception.ToString()
            Start-Sleep -Seconds 1
        }
    }
    return $false
}
