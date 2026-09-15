#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$InstallPath = "$env:ProgramFiles\MediFlow Server"
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$executable = Join-Path $InstallPath 'MediFlow.Api.exe'
$configuration = Join-Path $InstallPath 'appsettings.Local.json'

function ConvertFrom-SecureValue {
    param([Security.SecureString]$Value)
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Value)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
}

if (-not (Test-Path -LiteralPath $executable) -or -not (Test-Path -LiteralPath $configuration)) {
    throw 'A valid MediFlow installation was not found. Complete the server installation first.'
}

$env:ASPNETCORE_ENVIRONMENT = 'Production'
Push-Location $InstallPath
try {
    & $executable --list-admins
    if ($LASTEXITCODE -ne 0) { throw 'Could not list the MediFlow administrators.' }

    $username = Read-Host 'Administrator username to recover'
    $password = ConvertFrom-SecureValue (Read-Host 'New password (minimum 12 characters)' -AsSecureString)
    $confirmation = ConvertFrom-SecureValue (Read-Host 'Confirm the new password' -AsSecureString)
    if ($password.Length -lt 12) { throw 'The new password must contain at least 12 characters.' }
    if ($password -cne $confirmation) { throw 'The passwords do not match.' }

    $env:RecoveryAdmin__Username = $username
    $env:RecoveryAdmin__Password = $password
    & $executable --reset-admin-password
    if ($LASTEXITCODE -ne 0) { throw 'Administrator password recovery failed.' }
}
finally {
    Pop-Location
    Remove-Item Env:\RecoveryAdmin__Username -ErrorAction SilentlyContinue
    Remove-Item Env:\RecoveryAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    $password = $null
    $confirmation = $null
}
