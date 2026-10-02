[CmdletBinding()]
param(
    [string]$CertificatePath = (Join-Path $PSScriptRoot 'MediFlow-Server.cer'),
    [Parameter(Mandatory = $true)][ValidatePattern('^[a-fA-F0-9]{40}$')][string]$ExpectedThumbprint,
    [Parameter(Mandatory = $true)][uri]$ServerUrl
)
$ErrorActionPreference = 'Stop'
if ($ServerUrl.Scheme -ne 'https' -or $ServerUrl.UserInfo -or $ServerUrl.Query -or $ServerUrl.Fragment -or $ServerUrl.AbsolutePath -ne '/') {
    throw 'Supply the HTTPS server address shown by the installer, without a path or credentials.'
}
$certificate = [Security.Cryptography.X509Certificates.X509Certificate2]::new((Get-Item -LiteralPath $CertificatePath).FullName)
if ($certificate.Thumbprint -ne $ExpectedThumbprint -or $certificate.HasPrivateKey -or $certificate.NotBefore -gt (Get-Date) -or $certificate.NotAfter -lt (Get-Date)) {
    throw 'The public certificate does not match the installer fingerprint or is outside its validity dates.'
}
Write-Host "Trusting the MediFlow certificate with verified thumbprint $ExpectedThumbprint for this Windows user."
Import-Certificate -FilePath $CertificatePath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$healthUrl = $ServerUrl.AbsoluteUri.TrimEnd('/') + '/api/health'
$curl = Get-Command curl.exe -ErrorAction SilentlyContinue
if ($curl) {
    # Use a new TLS connection after importing trust; never bypass certificate checks.
    $status = & $curl.Source --silent --show-error --max-time 10 --output NUL --write-out '%{http_code}' $healthUrl
    if ($LASTEXITCODE -ne 0 -or $status -ne '200') { throw 'The server HTTPS health check failed.' }
} else {
    $response = Invoke-WebRequest $healthUrl -UseBasicParsing -TimeoutSec 10
    if ($response.StatusCode -ne 200) { throw 'The server health check failed.' }
}
$shortcut = Join-Path ([Environment]::GetFolderPath('Desktop')) 'MediFlow.url'
@('[InternetShortcut]', ('URL=' + $ServerUrl.AbsoluteUri)) | Set-Content -LiteralPath $shortcut -Encoding ASCII
Write-Host 'MediFlow workstation setup completed. Open the MediFlow shortcut on the desktop.' -ForegroundColor Green
