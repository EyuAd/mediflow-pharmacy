[CmdletBinding()]
param(
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$artifactRoot = Join-Path $repositoryRoot 'artifacts'
$packageRoot = Join-Path $artifactRoot 'windows-server'
$applicationOutput = Join-Path $packageRoot 'app'
$webRoot = Join-Path $repositoryRoot 'src\mediflow-web'
$webBuildRoot = Join-Path $artifactRoot 'frontend-build'
$apiProject = Join-Path $repositoryRoot 'src\MediFlow.Api\MediFlow.Api.csproj'
$archivePath = Join-Path $artifactRoot "MediFlow-Windows-Server-$Runtime.zip"
$checksumPath = "$archivePath.sha256"

if (Test-Path -LiteralPath $packageRoot) {
    Remove-Item -LiteralPath $packageRoot -Recurse -Force
}
if (Test-Path -LiteralPath $archivePath) {
    Remove-Item -LiteralPath $archivePath -Force
}
if (Test-Path -LiteralPath $checksumPath) {
    Remove-Item -LiteralPath $checksumPath -Force
}
if (Test-Path -LiteralPath $webBuildRoot) {
    Remove-Item -LiteralPath $webBuildRoot -Recurse -Force
}

New-Item -ItemType Directory -Path $applicationOutput -Force | Out-Null
New-Item -ItemType Directory -Path $webBuildRoot -Force | Out-Null

$webBuildFiles = @('index.html', 'package.json', 'package-lock.json', 'tsconfig.json', 'tsconfig.app.json', 'tsconfig.node.json', 'vite.config.ts')
foreach ($file in $webBuildFiles) {
    Copy-Item -LiteralPath (Join-Path $webRoot $file) -Destination $webBuildRoot
}
Copy-Item -LiteralPath (Join-Path $webRoot 'src') -Destination $webBuildRoot -Recurse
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

& dotnet publish $apiProject --configuration Release --runtime $Runtime --self-contained true --output $applicationOutput
if ($LASTEXITCODE -ne 0) { throw 'Windows server publish failed.' }

$publishedWebRoot = Join-Path $applicationOutput 'wwwroot'
New-Item -ItemType Directory -Path $publishedWebRoot -Force | Out-Null
Copy-Item -Path (Join-Path $webBuildRoot 'dist\*') -Destination $publishedWebRoot -Recurse -Force

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-windows-server.ps1') -Destination (Join-Path $packageRoot 'Install-MediFlowServer.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'update-windows-server.ps1') -Destination (Join-Path $packageRoot 'Update-MediFlowServer.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'reset-admin-password.ps1') -Destination (Join-Path $packageRoot 'Reset-MediFlowAdminPassword.ps1')
Copy-Item -LiteralPath (Join-Path $repositoryRoot 'docs\windows-server-deployment.md') -Destination (Join-Path $packageRoot 'README.md')
Copy-Item -LiteralPath (Join-Path $repositoryRoot 'docs\barcode-scanning.md') -Destination (Join-Path $packageRoot 'BARCODE-SCANNING.md')

Compress-Archive -Path (Join-Path $packageRoot '*') -DestinationPath $archivePath -CompressionLevel Optimal
Remove-Item -LiteralPath $webBuildRoot -Recurse -Force
$archiveHash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
"$archiveHash  $(Split-Path -Leaf $archivePath)" | Set-Content -LiteralPath $checksumPath -Encoding ASCII

Write-Host "Windows server package created: $archivePath"
Write-Host "SHA-256 checksum created: $checksumPath"
