#Requires -Version 7.0
param([string]$PostgreSqlBinPath = 'C:\Program Files\PostgreSQL\18\bin')
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$application = Join-Path $repository 'artifacts\windows-server\app'
$executable = Join-Path $application 'MediFlow.Api.exe'
if (-not (Test-Path -LiteralPath $executable)) { throw 'Publish the release first.' }
$runDirectory = Join-Path $repository ('artifacts\https-validation-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null
function Free-Port {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $listener.Start(); $result = $listener.LocalEndpoint.Port; $listener.Stop(); return $result
}
function Assert-True([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
$pgPort = Free-Port
$httpsPort = Free-Port
$httpPort = Free-Port
$data = Join-Path $runDirectory 'data'
$certificate = $null
$process = $null
$clusterStarted = $false
$clients = New-Object 'System.Collections.Generic.List[object]'
$environment = @{
    'ConnectionStrings__MediFlow' = "Host=127.0.0.1;Port=$pgPort;Database=release_test;Username=release_test;Pooling=false"
    'ASPNETCORE_ENVIRONMENT' = 'Production'
    'Urls' = "https://localhost:$httpsPort;http://127.0.0.1:$httpPort"
    'AllowedHosts' = 'localhost;127.0.0.1'
    'Network__RequireHttps' = 'true'
    'Backup__ScheduleEnabled' = 'false'
    'Backup__DirectoryPath' = (Join-Path $runDirectory 'Backups')
    'Security__DataProtectionDirectory' = (Join-Path $runDirectory 'SessionKeys')
    'BootstrapAdmin__Username' = 'release_admin'
    'BootstrapAdmin__FullName' = 'Release Test Administrator'
    'BootstrapAdmin__Password' = ([guid]::NewGuid().ToString('N') + '!')
    'RecoveryAdmin__Username' = 'release_admin'
    'RecoveryAdmin__Password' = ([guid]::NewGuid().ToString('N') + '!')
    'Kestrel__Certificates__Default__Subject' = ('MediFlow-Release-Test-' + [guid]::NewGuid().ToString('N'))
    'Kestrel__Certificates__Default__Store' = 'My'
    'Kestrel__Certificates__Default__Location' = 'CurrentUser'
    # This isolated test certificate is pinned below, never trusted globally.
    'Kestrel__Certificates__Default__AllowInvalid' = 'true'
}
$previous = @{}
foreach ($key in $environment.Keys) { $previous[$key] = [Environment]::GetEnvironmentVariable($key, 'Process'); [Environment]::SetEnvironmentVariable($key, $environment[$key], 'Process') }
Add-Type -TypeDefinition @'
using System;
using System.Net;
using System.Net.Http;
using System.Net.Security;
public static class MediFlowPinnedTestClient {
    public static HttpClient Create(string thumbprint) {
        var handler = new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = false };
        handler.ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
            certificate != null && certificate.Thumbprint == thumbprint &&
            certificate.NotBefore.ToUniversalTime() <= DateTime.UtcNow && certificate.NotAfter.ToUniversalTime() > DateTime.UtcNow &&
            (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) == SslPolicyErrors.None;
        return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
    }
}
'@
function Request($Client, [string]$Method, [string]$Path, $Body = $null) {
    $request = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($Method), "https://localhost:$httpsPort$Path")
    try {
        if ($null -ne $Body) { $request.Content = [Net.Http.StringContent]::new(($Body | ConvertTo-Json -Depth 8 -Compress), [Text.Encoding]::UTF8, 'application/json') }
        return $Client.SendAsync($request).GetAwaiter().GetResult()
    } finally { $request.Dispose() }
}
function Read-Json($Response) { return $Response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json }
try {
    & (Join-Path $PostgreSqlBinPath 'initdb.exe') -D $data -U release_test --auth=trust --encoding=UTF8 --locale=C | Out-Null
    Assert-True ($LASTEXITCODE -eq 0) 'Isolated PostgreSQL initialization failed.'
    & (Join-Path $PostgreSqlBinPath 'pg_ctl.exe') -D $data -l (Join-Path $runDirectory 'postgres.log') -o "-h 127.0.0.1 -p $pgPort" -w start
    Assert-True ($LASTEXITCODE -eq 0) 'Isolated PostgreSQL startup failed.'
    $clusterStarted = $true
    & (Join-Path $PostgreSqlBinPath 'createdb.exe') -h 127.0.0.1 -p $pgPort -U release_test release_test
    Assert-True ($LASTEXITCODE -eq 0) 'Test database creation failed.'
    $certificate = New-SelfSignedCertificate -Type SSLServerAuthentication -Subject ("CN=" + $environment.Kestrel__Certificates__Default__Subject) -DnsName localhost -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddHours(2)
    Push-Location $application
    try {
        & $executable --bootstrap-admin > (Join-Path $runDirectory 'bootstrap.log') 2>&1
        Assert-True ($LASTEXITCODE -eq 0) 'Packaged migration/bootstrap failed; inspect the private test log.'
    } finally { Pop-Location }
    $process = Start-Process -FilePath $executable -WorkingDirectory $application -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runDirectory 'server.log') -RedirectStandardError (Join-Path $runDirectory 'server-error.log')
    $admin = [MediFlowPinnedTestClient]::Create($certificate.Thumbprint); $clients.Add($admin)
    $ready = $false
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        if ($process.HasExited) { throw 'Packaged HTTPS process exited; inspect its test log.' }
        try { $response = Request $admin GET '/api/health'; $ready = $response.IsSuccessStatusCode; $response.Dispose() } catch { Start-Sleep -Milliseconds 500 }
        if ($ready) { break }
    }
    Assert-True $ready 'Packaged HTTPS health check failed.'
    $response = Request $admin POST '/api/auth/login' @{ username = 'release_admin'; password = $environment.BootstrapAdmin__Password }
    Assert-True ($response.StatusCode -eq 200) 'Admin login failed.'
    $cookie = $response.Headers.GetValues('Set-Cookie') -join ';'
    Assert-True ($cookie -match '(?i)secure' -and $cookie -match '(?i)httponly' -and $cookie -match '(?i)samesite=strict') 'Secure cookie attributes are missing.'
    $originalCookie = $cookie.Split(';')[0]
    $response.Dispose()
    $recoveryDump = Join-Path $runDirectory 'before-password-reset.dump'
    & (Join-Path $PostgreSqlBinPath 'pg_dump.exe') --format=custom --no-owner --no-privileges -h 127.0.0.1 -p $pgPort -U release_test -d release_test -f $recoveryDump
    Assert-True ($LASTEXITCODE -eq 0) 'Release test safety dump failed.'
    $response = Request $admin GET '/api/reports/stock?includeZeroStock=true'
    Assert-True ($response.StatusCode -eq 200 -and (Read-Json $response).rows.Count -eq 0) 'Fresh production-style database is not clean.'
    $response.Dispose()
    $password = [guid]::NewGuid().ToString('N') + '!'
    $response = Request $admin POST '/api/users' @{ username = 'release_cashier'; fullName = 'Test Cashier'; password = $password; role = 'Cashier' }
    Assert-True ($response.StatusCode -eq 201) 'Test cashier creation failed.'
    $userId = (Read-Json $response).id; $response.Dispose()
    $cashier = [MediFlowPinnedTestClient]::Create($certificate.Thumbprint); $clients.Add($cashier)
    $response = Request $cashier POST '/api/auth/login' @{ username = 'release_cashier'; password = $password }
    Assert-True ($response.StatusCode -eq 200) 'Cashier login failed.'; $response.Dispose()
    $response = Request $cashier GET '/api/reports/stock'
    Assert-True ($response.StatusCode -eq 403) 'Cashier could read administrator stock valuation.'; $response.Dispose()
    $pharmacistPassword = [guid]::NewGuid().ToString('N') + '!'
    $response = Request $admin POST '/api/users' @{ username = 'release_pharmacist'; fullName = 'Test Pharmacist'; password = $pharmacistPassword; role = 'Pharmacist' }
    Assert-True ($response.StatusCode -eq 201) 'Test pharmacist creation failed.'; $response.Dispose()
    $pharmacist = [MediFlowPinnedTestClient]::Create($certificate.Thumbprint); $clients.Add($pharmacist)
    $response = Request $pharmacist POST '/api/auth/login' @{ username = 'release_pharmacist'; password = $pharmacistPassword }
    Assert-True ($response.StatusCode -eq 200) 'Pharmacist login failed.'
    $pharmacistSession = Read-Json $response; $response.Dispose()
    foreach ($permission in @('sales.prepare', 'sales.submit', 'payments.receive', 'returns.execute')) {
        Assert-True ($pharmacistSession.permissions -contains $permission) "Pharmacist is missing $permission."
    }
    foreach ($path in @('/api/sales/queue', '/api/credit', '/api/returns/approved')) {
        $response = Request $pharmacist GET $path
        Assert-True ($response.StatusCode -eq 200) "Combined pharmacist role could not open $path."; $response.Dispose()
    }
    foreach ($path in @('/api/reports/stock', '/api/users', '/api/backups', '/api/returns/eligible-sales')) {
        $response = Request $pharmacist GET $path
        Assert-True ($response.StatusCode -eq 403) "Pharmacist could access administrator function $path."; $response.Dispose()
    }
    foreach ($active in @($false, $true)) {
        $response = Request $admin PUT "/api/users/$userId/active" @{ isActive = $active }
        Assert-True ($response.StatusCode -eq 204) 'Account status change failed.'; $response.Dispose()
        $response = Request $cashier GET '/api/auth/me'
        Assert-True ($response.StatusCode -eq 401) 'A revoked cashier session was accepted.'; $response.Dispose()
    }
    Push-Location $application
    try {
        & $executable --reset-admin-password > (Join-Path $runDirectory 'recovery.log') 2>&1
        Assert-True ($LASTEXITCODE -eq 0) 'Admin password recovery failed.'
    } finally { Pop-Location }
    $response = Request $admin GET '/api/auth/me'
    Assert-True ($response.StatusCode -eq 401) 'Password recovery did not revoke the session.'; $response.Dispose()
    $http = [Net.Http.HttpClient]::new(); $clients.Add($http)
    $response = $http.GetAsync("http://127.0.0.1:$httpPort/api/health").GetAwaiter().GetResult()
    Assert-True ($response.StatusCode -eq 400) 'Plain HTTP was not rejected.'; $response.Dispose()
    Stop-Process -Id $process.Id -Force; $process.WaitForExit()
    & (Join-Path $PostgreSqlBinPath 'pg_restore.exe') --clean --if-exists --no-owner --no-privileges --single-transaction --exit-on-error -h 127.0.0.1 -p $pgPort -U release_test -d release_test $recoveryDump
    Assert-True ($LASTEXITCODE -eq 0) 'Transactional restore failed.'
    $sessionPath = [IO.Path]::GetFullPath($environment.Security__DataProtectionDirectory)
    Assert-True ($sessionPath.StartsWith($runDirectory + '\', [StringComparison]::OrdinalIgnoreCase)) 'Invalid test session-key path.'
    Move-Item -LiteralPath $sessionPath -Destination (Join-Path $runDirectory 'RetiredSessionKeys')
    $process = Start-Process -FilePath $executable -WorkingDirectory $application -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runDirectory 'restored-server.log') -RedirectStandardError (Join-Path $runDirectory 'restored-server-error.log')
    $oldSession = [MediFlowPinnedTestClient]::Create($certificate.Thumbprint); $clients.Add($oldSession)
    $oldSession.DefaultRequestHeaders.Add('Cookie', $originalCookie)
    $ready = $false
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        try { $response = Request $admin GET '/api/health'; $ready = $response.IsSuccessStatusCode; $response.Dispose() } catch { Start-Sleep -Milliseconds 500 }
        if ($ready) { break }
    }
    Assert-True $ready 'Restored release failed to restart.'
    $response = Request $oldSession GET '/api/auth/me'
    Assert-True ($response.StatusCode -eq 401) 'Restoring an old password/session version revived an old cookie.'; $response.Dispose()
    $response = Request $admin POST '/api/auth/login' @{ username = 'release_admin'; password = $environment.BootstrapAdmin__Password }
    Assert-True ($response.StatusCode -eq 200) 'Restored credentials could not log in with a new session.'; $response.Dispose()
    Write-Host 'PASS: self-contained release, clean PostgreSQL, pinned HTTPS, secure cookie, combined pharmacist/cashier permissions, administrator boundaries, session revocation, HTTP rejection, transactional restore and retired-cookie rejection after restart.' -ForegroundColor Green
} finally {
    foreach ($client in $clients) { $client.Dispose() }
    if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id -Force; $process.WaitForExit() }
    if ($clusterStarted) { & (Join-Path $PostgreSqlBinPath 'pg_ctl.exe') -D $data -m fast -w stop }
    if ($certificate) { Remove-Item -LiteralPath ("Cert:\CurrentUser\My\" + $certificate.Thumbprint) }
    foreach ($key in $environment.Keys) { [Environment]::SetEnvironmentVariable($key, $previous[$key], 'Process') }
    Write-Host "Isolated release-test files retained at $runDirectory"
}
