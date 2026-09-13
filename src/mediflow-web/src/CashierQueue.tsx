import { useCallback, useEffect, useState } from 'react'
import { salesApi, type SaleSummary } from './api'

export function CashierQueue() {
  const [sales, setSales] = useState<SaleSummary[]>([])
  const [error, setError] = useState('')
  const load = useCallback(async () => { try { setSales(await salesApi.listQueue()); setError('') } catch (reason) { setError(reason instanceof Error ? reason.message : 'Could not load cashier queue.') } }, [])
  useEffect(() => { const timer = window.setTimeout(() => void load(), 0); const interval = window.setInterval(() => void load(), 10_000); return () => { window.clearTimeout(timer); window.clearInterval(interval) } }, [load])
  return <section aria-labelledby="queue-title">
    <div className="section-heading"><div><p className="eyebrow">Payment desk</p><h2 id="queue-title">Cashier queue</h2></div><button className="secondary-button" type="button" onClick={() => void load()}>Refresh</button></div>
    <p className="muted">Submitted sales appear here with stock reserved. Payment and receipt completion is the next project step.</p>
    {error && <p className="error" role="alert">{error}</p>}
    <div className="queue-grid">{sales.map((sale) => <article className="queue-card" key={sale.id}>
      <div><span className="pill active">Ready for payment</span><strong>{(sale.totalMinor / 100).toFixed(2)} {sale.currency}</strong></div>
      <p>{sale.patientName || 'Walk-in customer'} · Prepared by {sale.pharmacistName}</p>
      <ul>{sale.items.map((item) => <li key={item.id}><span>{item.medicineName} × {item.quantity}</span><span>{(item.lineTotalMinor / 100).toFixed(2)} {sale.currency}</span></li>)}</ul>
      <small>Submitted {sale.submittedAtUtc ? new Date(sale.submittedAtUtc).toLocaleString() : '—'}</small>
    </article>)}</div>
    {sales.length === 0 && !error && <div className="empty-panel"><h3>No customers waiting</h3><p>New pharmacist handoffs will appear automatically.</p></div>}
  </section>
}
