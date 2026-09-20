# Windows server deployment

The next application update includes an additive migration for sale cancellations
and credit repayments. Use the normal updater with its pre-update backup; do not
copy just the frontend. Production daily backups are enabled at 20:00 Ethiopia
time by default. Check the schedule status after installation and follow the
[client acceptance checklist](client-acceptance-checklist.md).

MediFlow runs entirely on the pharmacy's private local network. One Windows
computer hosts PostgreSQL, the MediFlow Windows service, and the web interface.
The pharmacist and cashier computers open the server address in a browser. The
system does not require internet access during normal use.

The final pharmacy name is not required for installation. The current MediFlow
name can be replaced later without changing the database or reinstalling
PostgreSQL.

## Server prerequisites

- Windows 10 or Windows 11, 64-bit
- PostgreSQL 18 installed and running locally
- A Private Windows network profile
- A fixed LAN address for the server, preferably configured as a router DHCP
  reservation
- A UPS for the server computer and router

The deployment package is self-contained, so the client server does not need the
.NET SDK, Node.js, or internet access.

## Build the deployment package

Run this command from the repository in a normal PowerShell window:

```powershell
.\scripts\publish-windows-server.ps1
```

The script builds the React frontend and self-contained .NET server, then creates:

```text
artifacts\MediFlow-Windows-Server-win-x64.zip
artifacts\MediFlow-Windows-Server-win-x64.zip.sha256
```

The checksum file can be retained with the ZIP to verify that a copied installer
has not been damaged.

Copy that ZIP file to the pharmacy server and extract it to a temporary folder.

## First installation

Open PowerShell **as Administrator**, change to the extracted folder, and run:

```powershell
.\Install-MediFlowServer.ps1
```

The installer:

1. verifies that PostgreSQL 18 is installed;
2. creates or connects to the `mediflow` database and `mediflow_app` account;
3. stores the database connection in an administrator-protected local file;
4. applies pending database migrations;
5. creates the first application administrator if the database is new;
6. installs an automatically starting Windows service;
7. configures Windows to restart the service after unexpected failures;
8. opens TCP port 5080 for Private networks only; and
9. starts the service and verifies its health endpoint.

The installer asks for two different kinds of credentials:

- The **PostgreSQL administrator password** is requested only if the database
  must be created or repaired. It is not saved by MediFlow.
- The **MediFlow application administrator** is the account used on the login
  screen. Every employee must later receive an individual account.

If an interrupted update leaves the registered service without its application
files, restore it from the extracted package without recreating the database:

```powershell
.\Install-MediFlowServer.ps1 -Repair
```

If administrators already exist, the installer displays their usernames and
offers to reset one password. The password is replaced with a new Argon2id hash;
the old password cannot be displayed.

When installation finishes, it prints the server URL. Other pharmacy computers
use a URL such as `http://192.168.1.20:5080`. Bookmark that address on the
pharmacist and cashier computers.

## Install an application update

Create a fresh deployment ZIP, copy it to the server, and extract it. Open an
Administrator PowerShell window in the newly extracted folder and run:

```powershell
.\Update-MediFlowServer.ps1
```

Before replacing files, the updater creates and verifies a PostgreSQL backup. It
then stops the Windows service, archives the previous application files, and
preserves `appsettings.Local.json`. It
applies migrations, restarts the service, and verifies the health endpoint. If
the new service does not start correctly, the previous application files are
restored automatically. The database safety backup remains in:

```text
C:\ProgramData\MediFlow\UpdateBackups
```

Application backups created from the Admin screen remain in:

```text
C:\ProgramData\MediFlow\Backups
```

## Daily operation and troubleshooting

The service is named `MediFlowPharmacyServer` and starts automatically with
Windows. Administrators can inspect or restart it from `services.msc`.

Check the local health endpoint from the server:

```powershell
Invoke-WebRequest http://localhost:5080/api/health -UseBasicParsing
```

If the MediFlow administrator login is forgotten, open Administrator PowerShell
in the extracted deployment folder and run:

```powershell
.\Reset-MediFlowAdminPassword.ps1
```

The recovery command lists administrator usernames, securely prompts for a new
password, unlocks and activates the selected account, and records an audit event.

If the local health check works but another computer cannot connect, confirm that
both computers are on the same network, the server network profile is Private,
and the server's LAN address has not changed.

## Security boundary

The packaged release currently uses HTTP and must be limited to the pharmacy's
trusted, private LAN. Do not expose port 5080 to the internet or configure router
port forwarding. HTTPS certificate deployment should be completed before using
MediFlow on a shared or untrusted network.
