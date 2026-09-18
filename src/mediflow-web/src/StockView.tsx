import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { inventoryApi, type BatchStockSummary, type StockAdjustmentSummary } from './api'
import { expiryPillClass, expiryPriorityOrder, expiryStatus, type ExpiryPriority } from './expiry'

const money = new Intl.NumberFormat('en-ET', { style: 'currency', currency: 'ETB' })

export function StockView({ canAdjust = false }: { canAdjust?: boolean }) {
  const [batches, setBatches] = useState<BatchStockSummary[]>([])
  const [adjustments, setAdjustments] = useState<StockAdjustmentSummary[]>([])
  const [batchId, setBatchId] = useState('')
  const [quantityDelta, setQuantityDelta] = useState('')
  const [reason, setReason] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [expiryFilter, setExpiryFilter] = useState<ExpiryPriority | 'all'>('all')

  const prioritizedBatches = batches
    .map((item) => ({ item, status: expiryStatus(item.expiryDate) }))
    .sort(
      (left, right) =>
        expiryPriorityOrder[left.status.priority] - expiryPriorityOrder[right.status.priority] ||
        left.item.expiryDate.localeCompare(right.item.expiryDate),
    )
  const visibleBatches = prioritizedBatches.filter(
    ({ item, status }) =>
      expiryFilter === 'all' || (item.quantityOnHand > 0 && status.priority === expiryFilter),
  )

  const load = useCallback(async () => {
    try {
      const batchItems = await inventoryApi.listBatchStock()
      setBatches(batchItems)
      setBatchId((current) => current || batchItems[0]?.batchId || '')
      if (canAdjust) setAdjustments(await inventoryApi.listAdjustments())
      setError('')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load stock.')
    } finally {
      setLoading(false)
    }
  }, [canAdjust])

  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])

  async function adjustStock(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setSuccess('')
    try {
      await inventoryApi.createAdjustment({ batchId, quantityDelta: Number(quantityDelta), reason })
      setQuantityDelta('')
      setReason('')
      setSuccess('Adjustment recorded in the permanent stock ledger.')
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not adjust stock.')
    } finally {
      setSaving(false)
    }
  }

  return (
    <section aria-labelledby="stock-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Live inventory</p>
          <h2 id="stock-title">Batch stock</h2>
        </div>
        <span className="count-chip">
          {batches.length} {batches.length === 1 ? 'batch' : 'batches'}
        </span>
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
      <div className="expiry-stock-toolbar">
        <div>
          <strong>Expiry priority</strong>
          <span>Expired and critical batches appear first.</span>
        </div>
        <label>
          Show
          <select
            value={expiryFilter}
            onChange={(event) => setExpiryFilter(event.target.value as ExpiryPriority | 'all')}
          >
            <option value="all">All batches</option>
            <option value="expired">Expired</option>
            <option value="critical">Critical · 30 days or less</option>
            <option value="high">High · 31–60 days</option>
            <option value="watch">Watch · 61–90 days</option>
            <option value="normal">Normal · more than 90 days</option>
          </select>
        </label>
      </div>
      {canAdjust && (
        <form className="adjustment-form" onSubmit={(event) => void adjustStock(event)}>
          <div className="form-title">
            <h3>Record a stock adjustment</h3>
            <p className="muted">
              Use a positive quantity to add stock or a negative quantity to remove it. A reason is
              mandatory.
            </p>
          </div>
          <label>
            Batch
            <select required value={batchId} onChange={(event) => setBatchId(event.target.value)}>
              <option value="">Select a batch</option>
              {batches.map((item) => (
                <option key={item.batchId} value={item.batchId}>
                  {item.medicineName} · {item.batchNumber} · on hand {item.quantityOnHand}
                </option>
              ))}
            </select>
          </label>
          <label>
            Quantity change
            <input
              required
              step="0.001"
              type="number"
              value={quantityDelta}
              onChange={(event) => setQuantityDelta(event.target.value)}
              placeholder="e.g., -2 or 5"
            />
          </label>
          <label>
            Reason
            <textarea
              required
              minLength={3}
              maxLength={1000}
              value={reason}
              onChange={(event) => setReason(event.target.value)}
              placeholder="Damage, count correction, found stock…"
            />
          </label>
          <button
            className="primary-button compact"
            disabled={saving || !batchId || Number(quantityDelta) === 0}
            type="submit"
          >
            {saving ? 'Recording…' : 'Record adjustment'}
          </button>
        </form>
      )}
      <div className="table-wrap">
        {loading ? (
          <p className="table-message">Loading stock…</p>
        ) : batches.length === 0 ? (
          <p className="table-message">No stock has been received yet.</p>
        ) : (
          <>
            <table>
              <thead>
                <tr>
                  <th>Medicine</th>
                  <th>Batch</th>
                  <th>Expiry</th>
                  <th>On hand</th>
                  <th>Selling price</th>
                  <th>Warning</th>
                </tr>
              </thead>
              <tbody>
                {visibleBatches.map(({ item, status }) => (
                  <tr className={`expiry-row ${status.priority}`} key={item.batchId}>
                    <td>
                      <strong>{item.medicineName}</strong>
                      <span className="cell-note">{item.strength ?? '—'}</span>
                    </td>
                    <td>{item.batchNumber}</td>
                    <td>{item.expiryDate}</td>
                    <td>{item.quantityOnHand}</td>
                    <td>{money.format(item.sellingPriceMinor / 100)}</td>
                    <td>
                      {item.quantityOnHand <= 0 ? (
                        <span className="pill">No stock</span>
                      ) : (
                        <span className={`pill ${expiryPillClass(status.priority)}`}>
                          {status.label} · {status.detail}
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {visibleBatches.length === 0 && expiryFilter !== 'all' && (
              <p className="table-message">No stocked batches match this expiry priority.</p>
            )}
          </>
        )}
      </div>
      {canAdjust && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>When</th>
                <th>Medicine / batch</th>
                <th>Change</th>
                <th>Reason</th>
                <th>Administrator</th>
              </tr>
            </thead>
            <tbody>
              {adjustments.map((item) => (
                <tr key={item.id}>
                  <td>{new Date(item.occurredAtUtc).toLocaleString()}</td>
                  <td>
                    {item.medicineName}
                    <span className="cell-note">{item.batchNumber}</span>
                  </td>
                  <td>
                    <strong
                      className={item.quantityDelta > 0 ? 'positive-quantity' : 'negative-quantity'}
                    >
                      {item.quantityDelta > 0 ? '+' : ''}
                      {item.quantityDelta}
                    </strong>
                  </td>
                  <td>{item.reason}</td>
                  <td>{item.actorName}</td>
                </tr>
              ))}
            </tbody>
          </table>
          {adjustments.length === 0 && (
            <p className="table-message">No stock adjustments have been recorded yet.</p>
          )}
        </div>
      )}
    </section>
  )
}
