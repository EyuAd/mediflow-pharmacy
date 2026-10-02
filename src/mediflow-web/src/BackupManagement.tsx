import { useEffect, useState, type FormEvent } from 'react'
import { backupsApi, type BackupSummary, type BackupScheduleStatus } from './api'

const formatSize = (bytes: number) =>
  bytes < 1024 * 1024 ? `${(bytes / 1024).toFixed(1)} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`

function BackupTimestamp({ value }: { value: string }) {
  const date = new Date(value)
  return (
    <time className="backup-timestamp" dateTime={value}>
      <span>{date.toLocaleDateString()}</span>
      <span>{date.toLocaleTimeString()}</span>
    </time>
  )
}

export function BackupManagement() {
  const [backups, setBackups] = useState<BackupSummary[]>([])
  const [createReason, setCreateReason] = useState('Manual database backup')
  const [verifyReason, setVerifyReason] = useState('Pre-restore integrity check')
  const [busy, setBusy] = useState('')
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [schedule, setSchedule] = useState<BackupScheduleStatus | null>(null)

  useEffect(() => {
    const refreshSchedule = () =>
      backupsApi
        .schedule()
        .then(setSchedule)
        .catch(() => setSchedule(null))
    void refreshSchedule()
    const interval = window.setInterval(() => {
      void refreshSchedule()
      void backupsApi
        .list()
        .then(setBackups)
        .catch(() => {})
    }, 60_000)
    backupsApi
      .list()
      .then(setBackups)
      .catch((reason) =>
        setError(reason instanceof Error ? reason.message : 'Could not load backups.'),
      )
    return () => window.clearInterval(interval)
  }, [])

  async function create(event: FormEvent) {
    event.preventDefault()
    setBusy('create')
    setError('')
    setSuccess('')
    try {
      const backup = await backupsApi.create(createReason)
      setBackups((current) => [backup, ...current])
      setSuccess(`${backup.fileName} was created successfully.`)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Backup creation failed.')
    } finally {
      setBusy('')
    }
  }

  async function verify(id: string) {
    setBusy(id)
    setError('')
    setSuccess('')
    try {
      const verified = await backupsApi.verify(id, verifyReason)
      setBackups((current) => current.map((item) => (item.id === id ? verified : item)))
      setSuccess(`${verified.fileName} passed the file integrity checks.`)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Backup verification failed.')
    } finally {
      setBusy('')
    }
  }

  return (
    <section aria-labelledby="backups-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Disaster recovery</p>
          <h2 id="backups-title">Backup & recovery</h2>
        </div>
        <span className="count-chip">
          {backups.length} {backups.length === 1 ? 'local backup' : 'local backups'}
        </span>
      </div>
      <div className="backup-grid">
        <div className="backup-card">
          <h3>Automatic daily backup</h3>
          {!schedule ? (
            <p>Backup schedule status is unavailable.</p>
          ) : (
            <>
              <p>
                {schedule.enabled
                  ? `Enabled · every day at ${String(schedule.hourInEthiopia).padStart(2, '0')}:00 Ethiopia time. Missed backups run when the server starts.`
                  : 'Disabled in this environment. The Windows production server enables daily backups by default.'}
              </p>
              <p>
                {schedule.running
                  ? 'Creating and verifying a backup…'
                  : schedule.lastSuccessUtc
                    ? `Last verified backup: ${new Date(schedule.lastSuccessUtc).toLocaleString()}`
                    : 'No scheduled verification recorded in this session.'}
              </p>
              {schedule.nextAttemptUtc && (
                <p>Next check: {new Date(schedule.nextAttemptUtc).toLocaleString()}</p>
              )}
              {schedule.error && (
                <p className="error" role="alert">
                  {schedule.error}
                </p>
              )}
            </>
          )}
        </div>
        <form className="backup-card" onSubmit={create}>
          <h3>Create a database backup</h3>
          <p>Save a copy of the pharmacy database on the server for recovery.</p>
          <label>
            Reason
            <textarea
              value={createReason}
              minLength={5}
              maxLength={500}
              onChange={(event) => setCreateReason(event.target.value)}
              required
            />
          </label>
          <button className="primary-button" disabled={busy !== ''} type="submit">
            {busy === 'create' ? 'Creating backup…' : 'Create backup now'}
          </button>
        </form>
        <div className="backup-card recovery-card">
          <h3>Recovery safety</h3>
          <p>
            Verify a backup here before restoration. The actual restore is intentionally performed
            on the server while MediFlow is stopped.
          </p>
          <label>
            Verification reason
            <input
              value={verifyReason}
              minLength={5}
              maxLength={500}
              onChange={(event) => setVerifyReason(event.target.value)}
              required
            />
          </label>
          <small>
            Keep a second copy on encrypted removable storage. A backup on the server’s own disk is
            not enough.
          </small>
        </div>
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {success && (
        <p className="success" role="status">
          {success}
        </p>
      )}
      <div className="table-wrap">
        <table className="backup-table">
          <colgroup>
            <col className="backup-created-column" />
            <col />
            <col className="backup-size-column" />
            <col className="backup-integrity-column" />
            <col className="backup-checksum-column" />
            <col className="table-actions" />
          </colgroup>
          <thead>
            <tr>
              <th>Created</th>
              <th>Backup file</th>
              <th>Size</th>
              <th>Integrity</th>
              <th>Checksum</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {backups.map((backup) => (
              <tr key={backup.id}>
                <td>
                  <BackupTimestamp value={backup.createdAtUtc} />
                </td>
                <td>
                  <span className="backup-file-name" title={backup.fileName}>
                    {backup.fileName}
                  </span>
                </td>
                <td className="backup-size">{formatSize(backup.sizeBytes)}</td>
                <td>
                  <span className={`pill ${backup.integrityVerified ? 'active' : 'warning'}`}>
                    {backup.integrityVerified ? 'Verified' : 'Not yet verified'}
                  </span>
                  {backup.lastVerifiedAtUtc && (
                    <span className="cell-note">
                      <BackupTimestamp value={backup.lastVerifiedAtUtc} />
                    </span>
                  )}
                </td>
                <td>
                  <code className="backup-checksum" title={backup.sha256}>
                    {backup.sha256.slice(0, 12)}…
                  </code>
                </td>
                <td>
                  <div className="row-actions">
                    <button
                      className="text-button"
                      disabled={busy !== '' || verifyReason.trim().length < 5}
                      onClick={() => void verify(backup.id)}
                      type="button"
                    >
                      {busy === backup.id ? 'Verifying…' : 'Verify'}
                    </button>
                    <a className="text-button" href={backupsApi.downloadUrl(backup.id)}>
                      Download
                    </a>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {backups.length === 0 && <p className="table-message">No backups have been created yet.</p>}
      </div>
    </section>
  )
}
