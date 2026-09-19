param([string]$PostgreSqlBinPath = 'C:\Program Files\PostgreSQL\18\bin')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$runDirectory = Join-Path $projectRoot ('artifacts\database-validation-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null
$dataDirectory = Join-Path $runDirectory 'data'
$listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
$listener.Start()
$testPort = $listener.LocalEndpoint.Port
$listener.Stop()
$started = $false
$previousConnection = $env:MEDIFLOW_TEST_POSTGRES
$previousBin = $env:MEDIFLOW_TEST_PG_BIN
try {
    & (Join-Path $PostgreSqlBinPath 'initdb.exe') -D $dataDirectory -U mediflow_test --auth=trust --encoding=UTF8 --locale=C
    if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the isolated test cluster.' }
    & (Join-Path $PostgreSqlBinPath 'pg_ctl.exe') -D $dataDirectory -l (Join-Path $runDirectory 'postgres.log') -o "-h 127.0.0.1 -p $testPort" -w start
    if ($LASTEXITCODE -ne 0) { throw 'Could not start the isolated test cluster.' }
    $started = $true
    $env:MEDIFLOW_TEST_POSTGRES = "Host=127.0.0.1;Port=$testPort;Database=postgres;Username=mediflow_test;Pooling=false"
    $env:MEDIFLOW_TEST_PG_BIN = $PostgreSqlBinPath
    Push-Location $projectRoot
    try {
        dotnet test tests/MediFlow.Api.IntegrationTests --filter 'FullyQualifiedName~DatabaseWorkflowTests' --logger 'console;verbosity=normal'
        if ($LASTEXITCODE -ne 0) { throw 'Database workflow verification failed.' }
    } finally { Pop-Location }
} finally {
    $env:MEDIFLOW_TEST_POSTGRES = $previousConnection
    $env:MEDIFLOW_TEST_PG_BIN = $previousBin
    if ($started) { & (Join-Path $PostgreSqlBinPath 'pg_ctl.exe') -D $dataDirectory -m fast -w stop }
    Write-Host "Isolated test files retained at $runDirectory"
}
