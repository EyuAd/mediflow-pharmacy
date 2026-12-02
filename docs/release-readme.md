# MediFlow - Windows server handover

Release `2026.12.02` supports one-PC dispensing and payment with one pharmacist login.

Read the separately supplied **MediFlow-Setup-Backup-and-Update-Guide.pdf**.
It covers preparation, installation, workstations, operations, backups, recovery,
updates, troubleshooting and client acceptance. Keep it with this release.

## Before installation

- Use a supported 64-bit Windows computer and a private pharmacy LAN.
- Install PostgreSQL 18 separately. Its installer is not included.
- Keep the PostgreSQL administrator password in a password manager.
- The ZIP includes the .NET runtime; Node.js and the .NET SDK are not required.
- One PC can host the database, application and browser. Extra workstations are optional.
- Compare the ZIP's SHA-256 hash with the separately supplied .sha256 file.

Extract this ZIP to `C:\MediFlow-Installer` (the scripts and app folder must be
directly inside it). Open 64-bit PowerShell **as Administrator**:

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
Set-Location 'C:\MediFlow-Installer'
.\Install-MediFlowServer.ps1
```

The installer defaults to the Windows computer name. It prompts for database and
first MediFlow admin credentials, then prints the HTTPS address. Use ClientSetup
from `C:\ProgramData\MediFlow` to configure each workstation. The fresh database
defaults to `mediflow_production`; existing demo data is not included.

On the same PC, open `https://localhost:5080`. Create a Pharmacist account for daily
work; it can prepare sales, receive payment, print receipts, collect credit and
execute administrator-approved refunds. Return approval and administration remain
under an Admin login. The separate Cashier role remains available if needed.

## Existing installation

Extract a new release to `C:\MediFlow-Update`. Pause staff activity, open
Administrator PowerShell and run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
Set-Location 'C:\MediFlow-Update'
.\Update-MediFlowServer.ps1
```

Updates keep settings, take safety backups, migrate and check the server. Database
migrations are not automatically reversed. Old HTTP installations need
Enable-MediFlowHttps.ps1 and workstation trust first; follow the PDF.

## Contents

- app/: compiled application, browser assets and required runtime dependencies.
- Install/Update scripts: install or update the server.
- Enable-MediFlowHttps.ps1 and install-workstation.ps1: HTTPS and workstation setup.
- Restore-MediFlowBackup.ps1 and Reset-MediFlowAdminPassword.ps1: recovery tools.
- Verify-MediFlowServer.ps1: read-only server checks.
- secure-deployment.ps1: required helper; keep it beside the scripts.
- RELEASE.json: release identifier and source revision.

The ZIP contains no pharmacy database, credentials, source code, test files or
sample spreadsheets. The separate PDF and checksum are not inside this ZIP.
Complete the client-site checks before live use. Duplicate supplier invoices
currently require a purchase-history check; cloud backup and tax integration are
not part of this release.
