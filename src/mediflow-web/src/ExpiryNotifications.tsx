import { useEffect, useMemo, useState } from 'react'
import { inventoryApi, type BatchStockSummary } from './api'
import { expiryPillClass, expiryPriorityOrder, expiryStatus, type ExpiryPriority } from './expiry'

const priorities: Array<{ priority: ExpiryPriority; title: string; range: string }> = [
  { priority: 'expired', title: 'Expired', range: 'Remove from sale' },
  { priority: 'critical', title: 'Critical', range: '30 days or less' },
  { priority: 'high', title: 'High', range: '31–60 days' },
  { priority: 'watch', title: 'Watch', range: '61–90 days' },
  { priority: 'normal', title: 'Normal', range: 'More than 90 days' },
]

export function ExpiryNotifications({ onReview }: { onReview: () => void }) {
  const [batches, setBatches] = useState<BatchStockSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    inventoryApi
      .listBatchStock()
      .then((items) => {
        if (active) setBatches(items)
      })
      .catch((reason) => {
        if (active)
          setError(reason instanceof Error ? reason.message : 'Could not load expiry alerts.')
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => {
      active = false
    }
  }, [])

  const stocked = useMemo(
    () =>
      batches
        .filter((item) => item.quantityOnHand > 0)
        .map((item) => ({ item, status: expiryStatus(item.expiryDate) }))
        .sort(
          (left, right) =>
            expiryPriorityOrder[left.status.priority] -
              expiryPriorityOrder[right.status.priority] ||
            left.item.expiryDate.localeCompare(right.item.expiryDate),
        ),
    [batches],
  )
  const counts = Object.fromEntries(
    priorities.map(({ priority }) => [
      priority,
      stocked.filter(({ status }) => status.priority === priority).length,
    ]),
  ) as Record<ExpiryPriority, number>
  const actionCount = counts.expired + counts.critical
  const upcoming = stocked.filter(({ status }) => status.priority !== 'normal').slice(0, 5)

  return (
    <section className="expiry-notifications" aria-labelledby="expiry-alert-title">
      <div className={`expiry-alert-heading ${actionCount > 0 ? 'urgent' : ''}`} aria-live="polite">
        <div>
          <p className="eyebrow">Expiry notifications</p>
          <h2 id="expiry-alert-title">
            {loading
              ? 'Checking medicine expiry dates…'
              : actionCount > 0
                ? `${actionCount} ${actionCount === 1 ? 'batch needs' : 'batches need'} immediate attention`
                : 'No immediate expiry action required'}
          </h2>
          {!loading && (
            <p>
              Priorities include stocked batches only. Critical means the medicine expires within 30
              days.
            </p>
          )}
        </div>
        <button className="secondary-button" onClick={onReview} type="button">
          Review all stock
        </button>
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {!loading && !error && (
        <>
          <div className="expiry-priority-grid" aria-label="Expiry priority summary">
            {priorities.map(({ priority, title, range }) => (
              <article className={`expiry-priority-card ${priority}`} key={priority}>
                <strong>{counts[priority]}</strong>
                <span>{title}</span>
                <small>{range}</small>
              </article>
            ))}
          </div>
          {upcoming.length > 0 && (
            <div className="expiry-alert-list">
              <h3>Most urgent batches</h3>
              {upcoming.map(({ item, status }) => (
                <article key={item.batchId}>
                  <div>
                    <strong>{item.medicineName}</strong>
                    <span>
                      Batch {item.batchNumber} · {item.quantityOnHand} on hand · expires{' '}
                      {item.expiryDate}
                    </span>
                  </div>
                  <span className={`pill ${expiryPillClass(status.priority)}`}>
                    {status.label} · {status.detail}
                  </span>
                </article>
              ))}
            </div>
          )}
        </>
      )}
    </section>
  )
}
