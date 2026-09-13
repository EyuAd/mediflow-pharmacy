import { useEffect, useState } from 'react'
import { inventoryApi, type BatchStockSummary } from './api'

const money = new Intl.NumberFormat('en-ET', { style: 'currency', currency: 'ETB' })

export function StockView() {
  const [batches, setBatches] = useState<BatchStockSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    const timer = window.setTimeout(() => {
      inventoryApi.listBatchStock().then(setBatches).catch((reason) => {
        setError(reason instanceof Error ? reason.message : 'Could not load stock.')
      }).finally(() => setLoading(false))
    }, 0)
    return () => window.clearTimeout(timer)
  }, [])

  return <section aria-labelledby="stock-title">
    <div className="section-heading"><div><p className="eyebrow">Live inventory</p><h2 id="stock-title">Batch stock</h2></div><span className="count-chip">{batches.length} batches</span></div>
    {error && <p className="error" role="alert">{error}</p>}
    <div className="table-wrap">
      {loading ? <p className="table-message">Loading stock…</p> : batches.length === 0 ? <p className="table-message">No stock has been received yet.</p> : <table>
        <thead><tr><th>Medicine</th><th>Batch</th><th>Expiry</th><th>On hand</th><th>Selling price</th><th>Warning</th></tr></thead>
        <tbody>{batches.map((item) => <tr key={item.batchId}>
          <td><strong>{item.medicineName}</strong><span className="cell-note">{item.strength ?? '—'}</span></td>
          <td>{item.batchNumber}</td><td>{item.expiryDate}</td><td>{item.quantityOnHand}</td><td>{money.format(item.sellingPriceMinor / 100)}</td>
          <td>{item.isExpired ? <span className="pill danger">Expired</span> : item.expiresSoon ? <span className="pill warning">Expires soon</span> : <span className="pill active">Eligible</span>}</td>
        </tr>)}</tbody>
      </table>}
    </div>
  </section>
}
