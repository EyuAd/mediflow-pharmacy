# Backup and Recovery

## Objectives

- Restore the pharmacy after database corruption, server failure, or accidental
  operational damage.
- Keep backup creation local and independent of internet access.
- Make restoration verifiable rather than assuming copied files are usable.

## Backup design

- PostgreSQL logical backups are created with supported PostgreSQL tooling by a
  scheduled server job.
- Write to a temporary file, verify command success, compute a checksum, then move
  the completed backup into its final name.
- Encrypt backups that leave the server.
- Record each run, file name, size, checksum, start/end time, and result.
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
3. Select a backup and validate its checksum and format.
4. Preserve the current database as a recovery artifact when safe.
5. Restore into a new database, not directly over the only existing database.
6. Run migration compatibility and integrity/reconciliation checks.
7. Point the application to the restored database after validation.
8. Verify login, catalogue count, stock ledger reconciliation, last receipt, and
   financial control totals.
9. Record the restore result and have the client sign off.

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

