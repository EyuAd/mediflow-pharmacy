# Backup and Recovery

## Implemented daily schedule

Production enables `Backup:ScheduleEnabled` and runs at
`Backup:DailyHourEthiopia` (default 20, or 20:00 Ethiopia time). Development leaves
the schedule disabled unless explicitly enabled. The API runs the scheduler as a
background service, so the installed Windows service must be running.

On startup it checks for a verified backup since the most recent daily deadline.
If overdue, it creates and verifies a backup immediately. A failure is visible on
the Backup & recovery screen, retried after 15 minutes, and logged without exposing
connection details. Each automatic attempt has a 10-minute timeout. Checks run
every minute. Manual verified backups can satisfy that day's deadline.

Backups use the configured directory and the existing download/integrity tools.
They are retained indefinitely; monitoring storage and keeping a second copy on
another device are still necessary. Agree retention before deployment. Schedule
status reloads every minute in the UI. File verification is not a full restore test.

Run `scripts/test-database-workflows.ps1` for a synthetic-data restore drill on an
isolated PostgreSQL instance. The client's own recovery environment must also pass
the [acceptance checklist](client-acceptance-checklist.md).

## Objectives

- Restore the pharmacy after database corruption, server failure, or accidental
  operational damage.
- Keep backup creation local and independent of internet access.
- Make restoration verifiable rather than assuming copied files are usable.

## Implemented backup design

- An administrator can create a PostgreSQL custom-format logical backup from the
  **Backup & recovery** screen.
- Write to a temporary file, verify command success, compute a checksum, then move
  the completed backup into its final name.
- Each backup has a JSON manifest containing its file name, size, SHA-256 checksum,
  creation time, and latest successful restore-readiness verification.
- Backup creation and verification require a reason and are recorded in the audit
  log. Only administrators have the required permissions.
- The default storage directory is `%LOCALAPPDATA%\MediFlow\Backups`. Production
  can override it with the `Backup:DirectoryPath` configuration value.
- **Download** copies a backup through the authenticated admin session. Encrypt
  backups that leave the server.
- Do not treat a backup on the same physical disk as sufficient protection.

## Proposed schedule

- Nightly logical backup retained locally.
- Daily copy to encrypted removable storage or a second local device.
- Optional encrypted off-site copy when internet connectivity is available in a
  later version; routine operation never depends on it.
- Initial retention target: 14 daily, 8 weekly, and 12 monthly backups, subject to
  client storage and legal-retention decisions.

## Recovery procedure

1. Stop MediFlow application writes.
2. Authenticate an administrator and record the requested reason.
3. Select **Verify** in MediFlow to validate the checksum and PostgreSQL format.
4. Download or locate the `.dump` file and its adjacent `.json` manifest on the
   server.
5. Stop the MediFlow API and ensure all workstation sessions are closed.
6. Open PowerShell as the authorized server operator and run:

```powershell
.\Restore-MediFlowBackup.ps1 `
  -BackupPath "C:\path\mediflow_....dump" `
  -Database "mediflow_production" `
  -Username "mediflow_production_app"
```

7. Confirm the exact database name and enter the PostgreSQL password only at the
   secure prompt. The script rechecks the checksum and backup format, then creates
   a pre-restore safety backup before changing the database. It refuses a running
   service or a target differing from the installed configuration. Restore uses
   one transaction: failures roll back database changes. Cookie keys are retired
   so an older backup cannot revive old sessions. Do not reuse retired keys.
8. Apply migration compatibility and integrity/reconciliation
   checks before reopening workstations.
9. Verify login, catalogue count, stock ledger reconciliation, last receipt, and
   financial control totals.
10. Preserve the console record and have the client sign off.

Never run the restore script while the API is running. A restore replaces the
database contents and intentionally cannot be triggered from a browser session.
Use Administrator PowerShell and run `Stop-Service MediFlowPharmacyServer` first.
After a successful restore, run the installed `MediFlow.Api.exe --migrate` from
its installation folder, then `Start-Service MediFlowPharmacyServer`. Log in again
and verify trusted HTTPS. On failure keep the service stopped and investigate;
use the safety backup if needed. A different server needs a new HTTPS certificate
and workstation trust. Cookie keys are not included in database backups.

## Required testing

- Perform a clean-machine restoration before pilot delivery.
- Repeat a restoration test at least monthly in operation.
- Test loss of the server disk, not only accidental deletion of a record.
- Document the recovery duration and the latest transaction represented by the
  chosen backup.

## Open recovery targets

The client must approve:

- Recovery point objective: acceptable amount of recent data loss.
- Recovery time objective: acceptable system downtime.
- Backup retention and off-site storage responsibility.
