# Backup and Recovery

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
.\scripts\restore-backup.ps1 `
  -BackupPath "C:\path\mediflow_....dump" `
  -Database "mediflow" `
  -Username "mediflow_app"
```

7. Confirm the exact database name and enter the PostgreSQL password only at the
   secure prompt. The script rechecks the checksum and backup format, then creates
   a pre-restore safety backup before changing the database.
8. Start MediFlow. Apply migration compatibility and integrity/reconciliation
   checks before reopening workstations.
9. Verify login, catalogue count, stock ledger reconciliation, last receipt, and
   financial control totals.
10. Preserve the console record and have the client sign off.

Never run the restore script while the API is running. A restore replaces the
database contents and intentionally cannot be triggered from a browser session.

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
