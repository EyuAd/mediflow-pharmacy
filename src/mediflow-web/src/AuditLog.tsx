import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { auditApi, type AuditEntrySummary } from './api'
import { downloadCsv } from './csv'

export function AuditLog() {
  const [entries, setEntries] = useState<AuditEntrySummary[]>([])
  const [search, setSearch] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      setEntries(await auditApi.list(search, from, to))
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load the audit log.')
    } finally {
      setLoading(false)
    }
  }, [search, from, to])
  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])
  function filter(event: FormEvent) {
    event.preventDefault()
    void load()
  }
  function exportCsv() {
    downloadCsv(
      `mediflow-audit-log-${from || 'all'}-to-${to || 'latest'}.csv`,
      ['Occurred at (UTC)', 'Actor', 'Action', 'Entity type', 'Entity ID', 'Reason'],
      entries.map((item) => [
        item.occurredAtUtc,
        item.actorName,
        item.action,
        item.entityType,
        item.entityId,
        item.reason,
      ]),
    )
  }
  return (
    <section aria-labelledby="audit-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Security and accountability</p>
          <h2 id="audit-title">Audit log</h2>
        </div>
        <div className="heading-actions">
          <span className="count-chip">
            Latest {entries.length} {entries.length === 1 ? 'event' : 'events'}
          </span>
          <button className="secondary-button" disabled={loading} onClick={exportCsv} type="button">
            Download CSV
          </button>
        </div>
      </div>
      <form className="audit-filters" onSubmit={filter}>
        <label>
          Search
          <input
            placeholder="Action, person, entity or reason"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
        </label>
        <label>
          From
          <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
        </label>
        <label>
          To
          <input type="date" value={to} onChange={(event) => setTo(event.target.value)} />
        </label>
        <button className="primary-button compact" type="submit">
          Apply filters
        </button>
      </form>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      <div className="table-wrap">
        {loading ? (
          <p className="table-message">Loading audit history…</p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>When</th>
                <th>Actor</th>
                <th>Action</th>
                <th>Record</th>
                <th>Reason</th>
              </tr>
            </thead>
            <tbody>
              {entries.map((item) => (
                <tr key={item.id}>
                  <td>{new Date(item.occurredAtUtc).toLocaleString()}</td>
                  <td>{item.actorName}</td>
                  <td>
                    <code>{item.action}</code>
                  </td>
                  <td>
                    {item.entityType}
                    <span className="cell-note">{item.entityId}</span>
                  </td>
                  <td>{item.reason || '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        {!loading && entries.length === 0 && (
          <p className="table-message">No audit events match these filters.</p>
        )}
      </div>
    </section>
  )
}
