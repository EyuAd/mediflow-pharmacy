# MediFlow
## Setup, backup and update guide
Release 2026.12.02 | 2 December 2026 | Windows x64

A practical guide for the pharmacy owner, installer and staff. Keep this PDF separately from the server ZIP, together with the ZIP checksum and your installation record. Keep passwords in a password manager, not in this document.

### What you receive
- MediFlow-Windows-Server-win-x64.zip: the application, required runtime and deployment/recovery scripts.
- MediFlow-Windows-Server-win-x64.zip.sha256: the checksum used to check that ZIP.
- This PDF: setup, daily operations, backups, restoration and future updates.

### Find the right instructions
| Page | Topic | Who uses it |
| 2 | Prepare Windows, network and PostgreSQL | Installer |
| 3 | Install the MediFlow server | Installer |
| 4 | Set up browser access and optional workstations | Installer |
| 5 | Accounts and opening the pharmacy system | Administrator |
| 6 | Catalogue, purchases and supplier Excel files | Administrator / stock staff |
| 7 | Dispensing, payments, returns and reports | Pharmacy staff |
| 8 | Daily backups and copies to another device | Backup owner |
| 9 | Restore a database backup | Authorized server operator |
| 10 | Install a future update | Installer |
| 11 | Troubleshooting and account recovery | Administrator / installer |
| 12 | Installation record and client acceptance | Owner / installer |

### Release status
The software has passed local automated and browser checks. The client's network, printer, startup and recovery checks must still be completed before live trading. MediFlow is the confirmed software name; the pharmacy's own receipt details must be agreed separately.

---
# 1. Prepare the server
One Windows PC can run the whole system: PostgreSQL, MediFlow and the employee's browser. A pharmacist can dispense, receive payment and print with one login. Extra computers on the private LAN are optional. Keep the PC on while working; after Windows starts, open MediFlow and confirm the server connects.

### Before you start
- Use supported, updated 64-bit Windows. Check the chosen Windows version with the installer before deployment.
- For extra workstations, use the same private LAN and a stable server address. One-PC operation can use https://localhost:5080 without another computer.
- Keep the PC on a suitable UPS. Include the router/network equipment if using extra workstations. Offline operation still needs power.
- Prepare the receipt printer driver and actual paper size. Hardware acceptance is a separate on-site step.
- Download PostgreSQL 18 for Windows x64 ahead of time if the site has no internet. It is not inside the MediFlow ZIP. The .NET runtime is included; Node.js and the .NET SDK are not needed on the client server.

### Install PostgreSQL 18 once
1. Use the Windows installer linked by the official PostgreSQL download page below. Choose PostgreSQL 18, not a beta release.
2. Run it as administrator. Include PostgreSQL Server and Command Line Tools. pgAdmin is optional for MediFlow operation.
3. Use the normal installation folder C:\Program Files\PostgreSQL\18 and port 5432 unless the installer has planned custom paths.
4. Create and securely save the password for the PostgreSQL administrator named postgres. You choose this password during PostgreSQL installation.
5. Finish installation. Stack Builder add-ons are not required by MediFlow. In Windows Services, confirm the PostgreSQL service is Running and set to Automatic.

Official installer source: https://www.postgresql.org/download/windows/

### Different accounts have different purposes
| Account | Used for |
| Windows administrator | Installing services, certificates and updates |
| PostgreSQL postgres | Initial database provisioning and database administration |
| mediflow_production_app | MediFlow's private database connection; chosen during setup |
| MediFlow administrator | Signing in to the pharmacy application and managing staff |

Do not give the database passwords to workstation users. Each employee needs their own MediFlow login.

---
# 2. Install the MediFlow server
Perform these steps on the computer selected as the server. Use a fresh production installation for the client; do not copy the developer's demo database.

### Copy and extract the release
1. Copy the ZIP, its .sha256 file and this PDF to the server using trusted media.
2. In PowerShell, calculate the ZIP hash. Open the .sha256 file in Notepad and compare the entire hash; upper/lower case does not matter.
```powershell
Get-FileHash -Algorithm SHA256 'C:\path\MediFlow-Windows-Server-win-x64.zip'
```
3. Replace C:\path with the actual folder. If the hashes differ, obtain a fresh copy before continuing.
4. Right-click the ZIP, choose Extract All, and extract to C:\MediFlow-Installer. Check that Install-MediFlowServer.ps1 and the app folder are directly inside that folder.

### Run installation
Open 64-bit Windows PowerShell as Administrator. Run each line separately:
```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
Set-Location 'C:\MediFlow-Installer'
hostname
.\Install-MediFlowServer.ps1
```
The installer uses the Windows computer name printed by hostname for the workstation address. If the installer has chosen a fixed LAN IP instead, supply it using -ServerAddress. The same address must be used in workstation browsers.

### Answer the setup prompts
1. Create the application database password for mediflow_production_app and save it securely.
2. Enter the existing PostgreSQL postgres password when requested. This is the password you chose on page 2.
3. Choose the first MediFlow administrator username, full name and a password of at least 12 characters. Save the exact username and password.

The installer creates the mediflow_production database, applies its schema, creates the administrator, configures HTTPS and the Windows service, and checks that the server responds. A nonempty business database is refused instead of being erased.

### Successful result
Wait for "MediFlow installation completed successfully." Save the workstation HTTPS address and certificate thumbprint. On the server, open https://localhost:5080 and sign in. Installation files go to C:\Program Files\MediFlow Server. Backups and workstation setup go to C:\ProgramData\MediFlow. A stopped/failed installation is not a completed installation; use page 11 before retrying.

---
# 3. Browser access and workstations
On one PC, open https://localhost:5080. PostgreSQL and MediFlow run on that same PC. Complete certificate trust for the Windows user who will use the browser, including a regular non-administrator user. Follow the setup below locally; repeat on extra workstations only if needed.

### Copy the public setup folder
1. The Windows administrator locates C:\ProgramData\MediFlow\ClientSetup on the PC hosting MediFlow.
2. Copy it to C:\MediFlow-ClientSetup locally, or to an extra workstation using trusted media.
3. Open SETUP.txt in the copied folder. Compare its certificate thumbprint with the value recorded directly from the server. Do not trust an unexplained replacement certificate.

### Create the shortcut
Open PowerShell as the Windows user who will use MediFlow. This is normally a regular PowerShell window; trusting the certificate applies to that current user.
```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
Set-Location 'C:\MediFlow-ClientSetup'
```
Copy and run the complete Install-MediFlowWorkstation.ps1 command from SETUP.txt. It already contains the correct HTTPS address and certificate thumbprint. On success, a MediFlow desktop shortcut is created.

### Check the connection
- Open the shortcut. The address should resemble https://PHARMACY-SERVER:5080, using the actual name chosen during installation.
- Use localhost only while browsing on the server itself. On another computer, localhost points to that other computer and cannot reach the pharmacy server.
- The page must open without a certificate warning. Check the server name, date/time and imported public certificate if it does not.
- Sign in with an individual MediFlow account. Disconnect internet and confirm operation; keep the LAN running if using extra workstations.

### Network and certificate upkeep
Keep the Windows network profile Private for the pharmacy LAN. The installer restricts application access to the private local subnet and blocks workstation access to PostgreSQL. Do not configure internet router port forwarding for this application.

The generated HTTPS certificate lasts two years. Record its expiry and renew before that date. A new server name/IP or replacement certificate needs updated ClientSetup trust on each workstation. The installer can use Enable-MediFlowHttps.ps1 during a maintenance window and distribute the newly generated setup folder afterward.

Never copy appsettings.Local.json or the SessionKeys directory to a workstation. They are not part of public workstation setup.

---
# 4. Accounts and first opening
Use a separate test installation for practice. The live client database should begin with real, checked catalogue and opening-stock records only. Keep the developer's demo installation separate.

### Verify a clean installation
In Administrator PowerShell on the server:
```powershell
Set-Location 'C:\MediFlow-Installer'
.\Verify-MediFlowServer.ps1 -ExpectClean
```
This reads service, HTTPS, firewall, database-role and backup status, and checks for demo business data. Run -ExpectClean only before creating the real catalogue or receiving stock. If the recent-backup check is not yet satisfied, create and verify a backup in the app, then repeat. After stock setup, omit -ExpectClean.

### Create staff accounts
In MediFlow, an administrator opens Users and creates an individual account for each employee. Confirm the correct role with the pharmacy owner.
| Role | Main duties |
| Administrator | Catalogue and stock setup, users, reports, backup controls and privileged corrections |
| Pharmacist | Prepare sales, record clinical details, take payments, print receipts, collect credit and execute approved refunds |
| Cashier (optional) | Payment-only role: receive queued sales, print receipts, collect credit and execute approved refunds |

Passwords are case-sensitive. Record credentials securely and hand them to the correct person. Deactivate departed employees. Deactivation or password recovery invalidates existing sessions on their next server request; an idle screen may remain visible until that request occurs.

### Agree receipt and operating details
- Confirm the pharmacy's legal name, address, telephone and required receipt identifiers with the owner. The current receipt header uses MediFlow; additional legal receipt fields need implementation/configuration before relying on them.
- Confirm receipt-printer paper width and print a sample on the actual device.
- This release does not calculate tax or provide an approved fiscal/tax-system integration. Agree the client's requirements and the supported scope before live use.
- Assign the person responsible for daily backups, copies to another device, disk-space checks and recovery contacts.

### Keep an installation record
Record the server name/address, database name and application database username on page 12. Store all passwords separately. Record the release identifier from RELEASE.json in the extracted package. Support needs the release identifier and exact error message, not a screenshot containing passwords.

---
# 5. Stock and supplier Excel imports
Create medicine or cosmetic products in the appropriate catalogue first. Use distinct entries for different strengths, sizes or shades. Set the selling unit carefully: a box of 100 tablets and one tablet are different quantities.

### Receive a purchase manually
Open Purchases, choose/add the supplier and enter the invoice reference. For each line, choose the product and enter the batch, complete expiry date, quantity, unit cost and selling price. Review everything, then choose Receive stock once.

### Import a supplier workbook
1. Ask the supplier for an unprotected .xlsx file containing real cell data. Photos, .xls files, macros and password-protected workbooks are not supported.
2. Open Purchases -> Import an Excel invoice. Choose the file, worksheet, header row and last item row. Exclude headings, notes and invoice totals from the item range.
3. Match description, batch, expiry, quantity and unit cost. Check suggested mappings. Select the correct day/month/year or month/day/year interpretation for text dates.
4. Review every row and match it to the correct active catalogue product. Add missing catalogue entries first. Preserve leading zeros in batch identifiers.
5. Check quantities against the selling unit. Convert pack quantities and pack costs together when needed; review the invoice arithmetic. Enter the selling price, which can differ from the supplier cost.
6. Confirm the reviewed rows, choose the supplier and enter the required invoice reference. Receive stock once after reviewing the final purchase.

### Important controls
- Opening or previewing an Excel file does not add stock. Stock changes only when the purchase is received.
- Dates must be complete Gregorian dates. Correct missing or month/year-only expiries with the supplier; do not invent a day to bypass validation.
- Each purchase supports up to 100 selected lines; the workbook limit is 5 MB. Split large invoices into clearly identified parts and reconcile them carefully.
- Check purchase history before receiving. Duplicate lines within a draft are checked, but the system does not yet block an entire previously received supplier invoice from being received again.
- Cosmetics use the same batch and expiry requirements. Products without a printed expiry need an agreed workflow before entry; do not make up expiry dates.

After receipt, inspect Stock and Reports -> Current stock. Compare quantity x unit cost with the supplier invoice and confirm batch, selling-unit and selling-price values. Resolve unexplained differences before live selling.

---
# 6. Daily pharmacy workflow
### Dispense and receive payment
1. The pharmacist opens Dispensing, searches by product name, batch or barcode, and selects the correct medicine/cosmetic and quantity. Review available stock and expiry information.
2. Add patient/prescription details where appropriate. Follow the pharmacy's prescription policy; enter a reason if using an allowed prescription-warning override.
3. Review the cart and choose Prepare for payment. Stock is reserved until paid or cancelled; payment is not taken yet.
4. Choose Continue to payment or open Cashier queue. With the same pharmacist login, select the sale, record payment and complete it once. No sign-out or account switch is needed; a separate cashier may also do this.
5. Print the numbered receipt. If printing fails after payment completed, reprint that receipt; do not take payment or create the sale again.

### Cancellations, returns and credit
The preparing pharmacist or administrator can cancel an unpaid sale with a reason, releasing reserved stock. Completed sales are corrected using the approved return workflow instead of deletion.

Customer credit needs an identified customer. Record partial or full repayments against the existing credit account. A repayment increases collections and reduces debt; it is not a new sale. Check the remaining balance and print the repayment receipt when needed.

Administrators approve returns; pharmacists or cashiers execute approved refunds. The current return supports one refund method. Cases requiring both a credit reduction and a cash refund need review; split-method returns are not supported.

### Expiry and stock review
| Priority | Expiry status |
| Expired | Remove from sale and follow the pharmacy's disposal/return procedure |
| Critical | 30 days or less remaining |
| High | 31-60 days remaining |
| Watch | 61-90 days remaining |
| Normal | More than 90 days remaining |

### Reports and end of day
Administrators use Reports for sales, returns, collections, credit and stock. Current stock includes medicines/cosmetics filters, batch search, reserved/available quantities, costs and selling values. Download CSV or print the report; current-stock printing uses A4 landscape. Retail stock value is potential sales value, not earned revenue or net profit.

At close, reconcile payments and receipt totals, review unpaid carts and credit, check expiry alerts, and confirm the latest backup. Each staff member should sign out before leaving a shared workstation.

---
# 7. Backups and copies to another device
MediFlow backs up the PostgreSQL database locally. Records include catalogue, batches, stock movements, purchases, sales, payments, clinical records, users and audit history. A database backup does not include the Windows installation, printer drivers or HTTPS private certificate.

### Automatic backup
The production default is 20:00 (8 PM) Ethiopia time every day. The MediFlow and PostgreSQL services must be running. After startup, the application checks for an overdue verified backup and catches up. Failed scheduled attempts are shown in Backup & recovery and retried after 15 minutes.

Automatic backup files are stored in C:\ProgramData\MediFlow\Backups unless the installer has set a different directory. Backups currently remain indefinitely; monitor free disk space and agree a retention policy.

### Manual backup and verification
1. Sign in as administrator and open Backup & recovery.
2. Enter a reason and choose Create backup now. Wait for success.
3. Enter the verification reason and choose Verify for that backup. Confirm its status becomes Verified.
4. Verification checks the checksum and readable PostgreSQL archive format. It does not replace an actual restoration test.

### Keep both files
Every normal backup consists of a .dump database file and a matching .json manifest with the same base name. The recovery script requires both. The app's Download button downloads the .dump only; copy its matching .json from the server as well, or copy the whole Backups folder using an administrator account.

Copy backup files regularly to an encrypted USB drive or another protected device. Keep a recent copy away from the server and disconnect removable media afterward. These external copies are not automatic. A backup on the server's own failed disk cannot protect against disk loss.

### Responsibility and recovery practice
- App backups are not automatically encrypted files. Use encrypted storage and restrict access because backups contain patient and staff data.
- Keep one verified copy before every planned update or major stock import.
- Arrange a monthly restoration drill on a separate test installation and compare stock, balances and the last receipt with written totals.
- Record the backup owner's name and retention decision on page 12. Do not delete the last known good copy.
- Online/cloud backup is not included in this release. Local operation does not need internet access.

---
# 8. Restore a database backup
An authorized Windows administrator performs recovery on the server during downtime. Restoration replaces database contents with the chosen snapshot. Transactions after that backup will not be present. Agree the recovery point with the owner before proceeding.

### Prepare the recovery
1. Confirm the correct .dump and matching .json files. Keep them together in a writable, protected server folder. Do not edit the manifest to force a checksum match.
2. Record the current last receipt, stock and account balances if the database is accessible. Keep the chosen backup and all existing safety copies.
3. Close all workstation sessions. Keep PostgreSQL running, but stop MediFlow.

Open Administrator PowerShell, using the extracted release scripts:
```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
Set-Location 'C:\MediFlow-Installer'
Stop-Service -Name MediFlowPharmacyServer
$backupPath = Read-Host 'Full path to the .dump file'
.\Restore-MediFlowBackup.ps1 -BackupPath $backupPath `
  -Database mediflow_production -Username mediflow_production_app
```
Use the actual database name/username if installation used different values. The script checks against the installed configuration. Confirm by typing the exact RESTORE database-name text requested, then enter the application database password securely.

### What the script does
It validates the checksum and archive, creates a safety backup of the current database, retires browser-session keys, and restores in one transaction. If the safety backup fails, restoration is not started. A failed restore rolls back database changes; keep MediFlow stopped and investigate the reported error before reopening.

After a successful restore, run migrations and restart:
```powershell
Set-Location 'C:\Program Files\MediFlow Server'
$env:ASPNETCORE_ENVIRONMENT = 'Production'
.\MediFlow.Api.exe --migrate
```
Continue only if the migration succeeded:
```powershell
Remove-Item Env:\ASPNETCORE_ENVIRONMENT
Start-Service -Name MediFlowPharmacyServer
```
Sign in again and compare users, last receipt, stock, revenue, returns and debt. Old sessions are revoked. Never put the retired session keys back.

For a failed/lost server, first install PostgreSQL and a compatible MediFlow release on the replacement, create its fresh database/configuration, then restore there. Redistribute its new ClientSetup certificate. Accounts/passwords return to their backup state; use administrator recovery on page 11 if necessary. If PostgreSQL cannot produce the mandatory safety backup, obtain technical recovery help rather than bypassing the guard.

---
# 9. Install a future update
Use a tested Windows server release ZIP supplied by the developer. The source-code ZIP from GitHub is not an installation package. Read the release notes, confirm supported upgrade/database compatibility and keep the previous release and this guide.

### Before updating
1. Agree a maintenance window with the pharmacy. Finish transactions and have all employees stop using MediFlow until checks are complete.
2. Create and verify a normal database backup in Backup & recovery. Copy its .dump and .json to the protected secondary device.
3. Compare the new ZIP's SHA-256 with its supplied checksum. Extract into a fresh C:\MediFlow-Update folder; avoid mixing files from different releases.

### Apply the update on the server
Open 64-bit PowerShell as Administrator:
```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
Set-Location 'C:\MediFlow-Update'
.\Update-MediFlowServer.ps1
```
Use Update-MediFlowServer.ps1 for an existing installation. The normal installer refuses an existing service. Do not manually copy files over the installed application or change database credentials to work around an update error.

### What is preserved
The updater preserves local settings and uses the existing database. It creates a verified database safety backup (with a matching manifest) in C:\ProgramData\MediFlow\UpdateBackups, saves the configuration and old application, stops the service, installs the release, applies database migrations and checks HTTPS.

Wait for "MediFlow was updated successfully." Reopen the app on the server and each workstation, refresh with Ctrl+F5, and check login, stock, the queue, a known receipt, reports and backups. Normal updates only change the server; browsers receive the new frontend. Recreate workstation trust only if the certificate/address changed.

### If an update fails
The updater attempts to restore the previous application files. Database migrations are not automatically reversed. Record the error and safety-backup path, keep staff out of the system, and obtain developer help before retrying or manually restoring a database. A health response alone does not prove all business functions are correct.

For an older HTTP installation, run Enable-MediFlowHttps.ps1 with the actual server name/address first, distribute the generated ClientSetup folder, verify HTTPS on every workstation, then apply the updater. Fresh installations from this handover already use HTTPS.

---
# 10. Troubleshooting and recovery
### First checks on the server
Open PowerShell as Administrator for service checks:
```powershell
Get-Service -Name 'MediFlowPharmacyServer','postgresql*'
curl.exe --fail --max-time 10 https://localhost:5080/api/health
```
Both services should be running. A healthy HTTPS response confirms that the web server responds; the deployment verifier also checks database and backup configuration. To inspect a running installation:
```powershell
Set-Location 'C:\MediFlow-Installer'
.\Verify-MediFlowServer.ps1
```

### Common problems
| Symptom | Action |
| Script not recognized / folder missing | Extract the ZIP first. Open the folder containing the .ps1 file and app folder. Use Set-Location to that exact folder. |
| Access denied / requires administrator | Run 64-bit PowerShell as Administrator for server installation, update or recovery. |
| Another computer cannot connect | Confirm server power, both services, private LAN, server name/IP and workstation certificate setup. Use the server address, not localhost. |
| Certificate warning | Confirm the selected server address, Windows date/time and certificate fingerprint. Re-run the trusted ClientSetup for that Windows user. Do not bypass the warning. |
| Login fails | Use the employee's MediFlow account, not postgres or mediflow_production_app. Check spelling, case and account status. |
| PostgreSQL authentication failed | Use the password for the database account actually named in the prompt. Do not guess or reinstall PostgreSQL over the existing database. |
| Old text/layout after update | Refresh with Ctrl+F5. Confirm the server was updated successfully and the correct server URL is open. |
| Backup failed | Check free disk space, permissions, PostgreSQL service and backup tools. The schedule retries; verify a successful backup afterward. |

### Forgotten MediFlow administrator password
On the server in Administrator PowerShell:
```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
Set-Location 'C:\MediFlow-Installer'
.\Reset-MediFlowAdminPassword.ps1
```
The script lists existing administrator usernames. Enter one exactly, then enter and confirm a new password of at least 12 characters. Existing sessions are invalidated. This resets a MediFlow administrator account, not the PostgreSQL postgres password.

The protected database configuration is C:\Program Files\MediFlow Server\appsettings.Local.json. Do not send its contents in screenshots or support messages. For unresolved errors, report the release ID, failed step and sanitized error text to the developer.

---
# 11. Client acceptance
Complete these checks on the client's PC and any optional workstations. Practice in a separate test installation. Record results before live use.

| Check | Result / tester / date |
| Trusted HTTPS opens on the PC and any extra workstations | __________________________ |
| Same pharmacist login dispenses, takes payment and prints offline | __________________________ |
| Roles and session revocation behave as expected | __________________________ |
| Cart, payment, stock deduction and receipt totals agree | __________________________ |
| Real receipt printer prints/reprints with correct margins | __________________________ |
| Excel quantities, units, costs and report totals reconcile | __________________________ |
| Backup copied to another device and restored in a test setup | __________________________ |
| Server reboot starts PostgreSQL/MediFlow and backup catch-up | __________________________ |
| Staff training, credentials and recovery contacts handed over | __________________________ |
| Scanner checks, when hardware is available | __________________________ |

### Installation record - never record passwords here
| Item | Record |
| Server computer name / fixed address | __________________________ |
| Workstation HTTPS address | __________________________ |
| Release ID / installation date | __________________________ |
| Database / database application username | __________________________ |
| Receipt printer / paper width | __________________________ |
| Certificate expiry / renewal owner | __________________________ |
| Backup owner / secondary storage location | __________________________ |
| Retention policy / next recovery drill | __________________________ |
| Developer/support contact | __________________________ |

### Scope and approval
The client must accept or resolve these limits before live use: duplicate supplier invoices need a history check; legal receipt details still need agreement; tax/fiscal integration and cloud backup are not included; non-expiring cosmetics and split-method returns require additional design. Local backup creation alone does not prove recovery after server failure.

Owner approval: ____________________  Installer: ____________________

Date: ____________________  Outstanding actions: ____________________

Keep this guide and the exact release ZIP after handover. Update the installation record whenever the server, certificate, database or software release changes.
