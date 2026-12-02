# MediFlow Windows installation

MediFlow is the confirmed product name. One Windows PC can host PostgreSQL,
MediFlow and the employee's browser. The Pharmacist role can prepare sales,
receive payments and print receipts with the same login. Extra workstations on
the private LAN and the separate payment-only Cashier role remain optional.
Normal operation, barcode scanning and Excel imports do not require internet.

## Prerequisites

- Supported, security-updated 64-bit Windows; prefer Windows 11.
- PostgreSQL 18 installed locally with automatic startup. Bring its installer
  separately if the client has no internet: it is not included in this ZIP.
- UPS; for extra workstations, a private Windows network and stable server name/IP.
- Individual staff accounts, printer driver and USB keyboard-mode scanner.
- PostgreSQL administrator password recorded in a password manager.

The package contains the .NET runtime and compiled frontend. The client does not
need Node.js, the .NET SDK or build tools.

## Fresh client installation

Copy the ZIP and its .sha256 file to the server. Compare
`Get-FileHash <zip-path> -Algorithm SHA256` with the supplied checksum.
Extract to `C:\MediFlow-Installer`. Open **64-bit PowerShell as Administrator**.
Run each line separately:

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
cd 'C:\MediFlow-Installer'
.\Install-MediFlowServer.ps1 -ServerAddress 'ACTUAL-SERVER-NAME'
```

Replace ACTUAL-SERVER-NAME with the client's Windows computer name or fixed LAN
IP, not Dell/HP (those are manufacturers). `hostname` displays the computer name.
ServerAddress is optional; the default is the current Windows computer name.

The installer creates **mediflow_production** and **mediflow_production_app**
by default. It refuses nonempty business databases; it does not copy development
data or erase records. It prompts securely for:

1. A new application database password (save it securely).
2. The PostgreSQL postgres password when provisioning is needed.
3. A MediFlow administrator username, full name and password (minimum 12 characters).

It applies migrations, protects configuration/data permissions, creates a
non-exportable HTTPS server key, configures automatic Windows service startup
and recovery, restricts the application firewall to the Private local subnet,
blocks PostgreSQL LAN access, and verifies trusted HTTPS locally.

Application: `C:\Program Files\MediFlow Server`

Protected configuration: `C:\Program Files\MediFlow Server\appsettings.Local.json`

Backups, session keys and workstation setup: `C:\ProgramData\MediFlow`

Never copy appsettings.Local.json to a workstation: it contains credentials.

## Browser access and optional workstations

For one-PC use, open `https://localhost:5080` on the PC hosting MediFlow. The
database and application services must be running on that PC. Complete certificate
trust below for the regular Windows user who operates the pharmacy; the setup
folder can be copied locally instead of transferred to another computer.

Copy only `C:\ProgramData\MediFlow\ClientSetup` from the server to each
workstation using trusted media. Independently compare the certificate thumbprint
with the server's installer output. This certificate contains no private key.
For the Windows user who will use MediFlow, run the command in SETUP.txt:

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
.\Install-MediFlowWorkstation.ps1 -ExpectedThumbprint 'EXACT-THUMBPRINT' -ServerUrl 'https://ACTUAL-SERVER-NAME:5080'
```

The script validates thumbprint/expiry, trusts that certificate for the current
Windows user, checks HTTPS and creates a desktop shortcut. Never bypass browser
certificate warnings. Repeat for other Windows users as needed. Renew the
certificate before its two-year expiry. A new server name/IP requires a new
certificate and updated workstation trust.

## Verify before real opening stock

```powershell
.\Verify-MediFlowServer.ps1 -ExpectClean
```

Checks are read-only. Follow the separate operations PDF or the repository's
handover guide and client acceptance checklist for actual printer, reboot,
restore and optional LAN/scanner tests. Create an individual Pharmacist account
for daily dispensing and payment; keep administrator tasks under an Admin login.
Practice in a separate test installation, not the production database.

## Updates and older HTTP installations

For an old HTTP installation, first enable HTTPS in a maintenance window:

```powershell
.\Enable-MediFlowHttps.ps1 -ServerAddress 'ACTUAL-SERVER-NAME'
```

Deploy the generated ClientSetup certificate on every workstation. Then run:

```powershell
.\Update-MediFlowServer.ps1
```

The updater verifies a database safety backup, stops the service before archiving
locked files, preserves local configuration, applies migrations and checks HTTPS.
On failure it restores old application files. Database migrations are not
automatically reversed: keep the safety backup and investigate compatibility
before restoring manually. Never copy just the frontend.

For missing application files on an already registered service:

```powershell
.\Install-MediFlowServer.ps1 -Repair -ServerAddress 'ACTUAL-SERVER-NAME'
```

Repair preserves saved database identifiers but regenerates the certificate.
Redistribute ClientSetup and recheck workstation trust afterwards.

## Operations

MediFlowPharmacyServer starts automatically on the same PC used for dispensing
and payment. After Windows starts, open MediFlow and check the connection.
Inspect services.msc or run:

```powershell
Get-Service MediFlowPharmacyServer
Invoke-WebRequest https://localhost:5080/api/health -UseBasicParsing
```

Reset-MediFlowAdminPassword.ps1 lists administrator usernames and securely
replaces a password. Old sessions are revoked on their next request. Production
daily verified backups run at 20:00 Ethiopia time, with startup catch-up.
Keep an encrypted secondary copy and monitor disk space. See BACKUP-RECOVERY.md.

Never expose the server to the internet, forward router ports, share credentials
or give guest Wi-Fi access to the pharmacy subnet. Certificate trust does not
replace Windows updates, LAN isolation and physical server protection.
