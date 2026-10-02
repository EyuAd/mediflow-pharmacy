[CmdletBinding()]
param(
    [ValidateSet('win-x64')][string]$Runtime = 'win-x64',
    [ValidatePattern('^[a-zA-Z0-9._-]+$')][string]$ReleaseId = '2026.10.01'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'secure-deployment.ps1')

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$artifactRoot = Join-Path $repositoryRoot 'artifacts'
$buildId = [guid]::NewGuid().ToString('N')
$publishedPackageRoot = Join-Path $artifactRoot 'windows-server'
$packageRoot = Join-Path $artifactRoot ('windows-server-build-' + $buildId)
$applicationOutput = Join-Path $packageRoot 'app'
$webRoot = Join-Path $repositoryRoot 'src\mediflow-web'
$webBuildRoot = Join-Path $artifactRoot ('frontend-build-' + $buildId)
$apiProject = Join-Path $repositoryRoot 'src\MediFlow.Api\MediFlow.Api.csproj'
$archivePath = Join-Path $artifactRoot "MediFlow-Windows-Server-$Runtime.zip"
$checksumPath = "$archivePath.sha256"
$pendingArchive = Join-Path $artifactRoot ("MediFlow-pending-$buildId.zip")
$previousPackageRoot = Join-Path $artifactRoot ('windows-server-previous-' + $buildId)

# Only remove known generated outputs inside this repository's artifacts folder.
$artifactRoot = Assert-MediFlowDirectory $artifactRoot
foreach ($target in @($packageRoot, $webBuildRoot, $publishedPackageRoot, $previousPackageRoot, $archivePath, $pendingArchive, $checksumPath)) {
    $resolved = Assert-MediFlowDirectory $target
    if (-not $resolved.StartsWith($artifactRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid generated output path.' }
}

# Build in a fresh staging directory. A build failure must not erase a release.
foreach ($process in (Get-Process -Name 'MediFlow.Api' -ErrorAction SilentlyContinue)) {
    $processPath = $process.Path
    if ($processPath -and $processPath.StartsWith($publishedPackageRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw 'The release package is in use by a test server. Stop that test before publishing.'
    }
}

New-Item -ItemType Directory -Path $applicationOutput -Force | Out-Null
New-Item -ItemType Directory -Path $webBuildRoot -Force | Out-Null

$webBuildFiles = @('index.html', 'package.json', 'package-lock.json', 'tsconfig.json', 'tsconfig.app.json', 'tsconfig.node.json', 'vite.config.ts')
foreach ($file in $webBuildFiles) {
    Copy-Item -LiteralPath (Join-Path $webRoot $file) -Destination $webBuildRoot
}
Copy-Item -LiteralPath (Join-Path $webRoot 'src') -Destination $webBuildRoot -Recurse
Copy-Item -LiteralPath (Join-Path $webRoot 'scripts') -Destination $webBuildRoot -Recurse
if (Test-Path -LiteralPath (Join-Path $webRoot 'public')) {
    Copy-Item -LiteralPath (Join-Path $webRoot 'public') -Destination $webBuildRoot -Recurse
}

Push-Location $webBuildRoot
try {
    & npm ci
    if ($LASTEXITCODE -ne 0) { throw 'Frontend dependency installation failed.' }
    & npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Frontend production build failed.' }
}
finally {
    Pop-Location
}

& dotnet publish $apiProject --configuration Release --runtime $Runtime --self-contained true -p:DebugSymbols=false -p:DebugType=None --output $applicationOutput
if ($LASTEXITCODE -ne 0) { throw 'Windows server publish failed.' }

$publishedWebRoot = Join-Path $applicationOutput 'wwwroot'
New-Item -ItemType Directory -Path $publishedWebRoot -Force | Out-Null
Copy-Item -Path (Join-Path $webBuildRoot 'dist\*') -Destination $publishedWebRoot -Recurse -Force

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-windows-server.ps1') -Destination (Join-Path $packageRoot 'Install-MediFlowServer.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'update-windows-server.ps1') -Destination (Join-Path $packageRoot 'Update-MediFlowServer.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'reset-admin-password.ps1') -Destination (Join-Path $packageRoot 'Reset-MediFlowAdminPassword.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'secure-deployment.ps1') -Destination $packageRoot
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-workstation.ps1') -Destination $packageRoot
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'enable-https.ps1') -Destination (Join-Path $packageRoot 'Enable-MediFlowHttps.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'restore-backup.ps1') -Destination (Join-Path $packageRoot 'Restore-MediFlowBackup.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'verify-client-server.ps1') -Destination (Join-Path $packageRoot 'Verify-MediFlowServer.ps1')
Copy-Item -LiteralPath (Join-Path $repositoryRoot 'docs\release-readme.md') -Destination (Join-Path $packageRoot 'README.md')
$sourceCommit = (& git -C $repositoryRoot rev-parse HEAD | Out-String).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Could not identify the source revision.' }
$sourceChanges = (& git -C $repositoryRoot status --porcelain | Out-String).Trim()
@{ releaseId = $ReleaseId; sourceCommit = $sourceCommit; sourceModified = [bool]$sourceChanges; runtime = $Runtime; builtAtUtc = (Get-Date).ToUniversalTime().ToString('o'); guide = 'MediFlow-Setup-Backup-and-Update-Guide.pdf (supplied separately)' } |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $packageRoot 'RELEASE.json') -Encoding UTF8
# Fail closed if private or development files entered the generated release.
$excluded = Get-ChildItem -LiteralPath $packageRoot -Recurse -File | Where-Object {
    $_.Name -match '^appsettings\.(Local|Development)\.json$|^\.env($|\.)|^secrets\.json$' -or
    $_.Extension -in @('.pdb', '.dump', '.pfx', '.pem', '.key', '.log', '.xlsx', '.csv', '.pdf', '.ts', '.tsx', '.cs') -or
    $_.FullName -match '\\(node_modules|\.git|SessionKeys|Backups)\\'
}
if ($excluded) { throw 'Private, development or non-deployment files were found in the generated package.' }

Compress-Archive -Path (Join-Path $packageRoot '*') -DestinationPath $pendingArchive -CompressionLevel Optimal
$archiveHash = (Get-FileHash -LiteralPath $pendingArchive -Algorithm SHA256).Hash.ToLowerInvariant()
if (Test-Path -LiteralPath $publishedPackageRoot) {
    Move-Item -LiteralPath $publishedPackageRoot -Destination $previousPackageRoot
}
try {
    Move-Item -LiteralPath $packageRoot -Destination $publishedPackageRoot
} catch {
    if (Test-Path -LiteralPath $previousPackageRoot) { Move-Item -LiteralPath $previousPackageRoot -Destination $publishedPackageRoot }
    throw
}
Move-Item -LiteralPath $pendingArchive -Destination $archivePath -Force
Remove-Item -LiteralPath $webBuildRoot -Recurse -Force
"$archiveHash  $(Split-Path -Leaf $archivePath)" | Set-Content -LiteralPath $checksumPath -Encoding ASCII

Write-Host "Windows server package created: $archivePath"
Write-Host "SHA-256 checksum created: $checksumPath"
Write-Host "Previous generated package retained at: $previousPackageRoot"
