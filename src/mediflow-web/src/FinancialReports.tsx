import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { reportsApi, type FinancialReport, type InventoryReport } from './api'

const today = () => { const value = new Date(); value.setMinutes(value.getMinutes() - value.getTimezoneOffset()); return value.toISOString().slice(0, 10) }
const methodLabels: Record<string, string> = { Cash: 'Cash', Card: 'Card', BankTransfer: 'Bank transfer', MobilePayment: 'Mobile payment', CustomerCredit: 'Customer credit' }

export function FinancialReports() {
  const [from, setFrom] = useState(today())
  const [to, setTo] = useState(today())
  const [report, setReport] = useState<FinancialReport | null>(null)
  const [inventory, setInventory] = useState<InventoryReport | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const load = useCallback(async () => {
    setLoading(true); setError('')
    try { const [financial, operational] = await Promise.all([reportsApi.financial(from, to), reportsApi.inventory()]); setReport(financial); setInventory(operational) }
    catch (reason) { setError(reason instanceof Error ? reason.message : 'Could not load financial report.') }
    finally { setLoading(false) }
  }, [from, to])
  useEffect(() => { const timer = window.setTimeout(() => void load(), 0); return () => window.clearTimeout(timer) }, [load])
  const money = (minor: number) => `${(minor / 100).toFixed(2)} ${report?.currency || 'ETB'}`

  function applyDates(event: FormEvent) { event.preventDefault(); void load() }
  return <section className="financial-report" aria-labelledby="reports-title">
    <div className="section-heading no-print"><div><p className="eyebrow">Administration</p><h2 id="reports-title">Financial reports</h2></div><button className="secondary-button" disabled={!report} type="button" onClick={() => window.print()}>Print report</button></div>
    <form className="report-filters no-print" onSubmit={applyDates}><label>From<input type="date" value={from} onChange={(event) => setFrom(event.target.value)} /></label><label>To<input type="date" value={to} onChange={(event) => setTo(event.target.value)} /></label><button className="primary-button compact" type="submit">Apply dates</button></form>
    {error && <p className="error" role="alert">{error}</p>}{loading && <p className="table-message">Calculating report…</p>}
    {report && !loading && <div className="report-print-area">
      <header className="report-print-header"><p className="eyebrow">MediFlow Pharmacy</p><h2>Financial summary</h2><p>{report.from} through {report.to} · Generated {new Date().toLocaleString()}</p></header>
      <div className="metric-grid">
        <article><span>Gross sales</span><strong>{money(report.grossSalesMinor)}</strong><small>{report.saleCount} completed sales</small></article>
        <article><span>Returns</span><strong>{money(report.returnsMinor)}</strong><small>Executed refunds</small></article>
        <article className="primary-metric"><span>Net revenue</span><strong>{money(report.netRevenueMinor)}</strong><small>Gross sales less returns</small></article>
        <article><span>Cash collected</span><strong>{money(report.cashCollectedMinor)}</strong><small>Excludes customer credit</small></article>
        <article><span>Outstanding credit</span><strong>{money(report.outstandingCreditMinor)}</strong><small>Balance at end date</small></article>
        <article><span>Estimated cost</span><strong>{money(report.estimatedCostMinor)}</strong><small>Batch cost snapshots</small></article>
        <article className="primary-metric"><span>Estimated gross profit</span><strong>{money(report.estimatedGrossProfitMinor)}</strong><small>Net revenue less estimated cost</small></article>
      </div>
      <div className="report-columns">
        <section><h3>Collections by method</h3><div className="table-wrap"><table><thead><tr><th>Method</th><th>Received</th><th>Refunded</th><th>Net</th></tr></thead><tbody>{report.paymentMethods.map((item) => <tr key={item.method}><td>{methodLabels[item.method] || item.method}</td><td>{money(item.receivedMinor)}</td><td>{money(item.refundedMinor)}</td><td><strong>{money(item.netCollectedMinor)}</strong></td></tr>)}</tbody></table>{report.paymentMethods.length === 0 && <p className="table-message">No payments in this period.</p>}</div></section>
        <section><h3>Daily totals</h3><div className="table-wrap"><table><thead><tr><th>Date</th><th>Sales</th><th>Gross</th><th>Returns</th><th>Net</th></tr></thead><tbody>{report.dailyTotals.map((item) => <tr key={item.date}><td>{item.date}</td><td>{item.saleCount}</td><td>{money(item.grossSalesMinor)}</td><td>{money(item.returnsMinor)}</td><td><strong>{money(item.netRevenueMinor)}</strong></td></tr>)}</tbody></table></div></section>
      </div>
      <section className="sales-detail"><h3>Completed sales detail</h3><div className="table-wrap"><table><thead><tr><th>Receipt</th><th>Completed</th><th>Customer</th><th>Cashier</th><th>Gross</th><th>Returns</th><th>Net</th><th>Est. profit</th></tr></thead><tbody>{report.sales.map((item) => <tr key={item.saleId}><td>{item.receiptNumber}</td><td>{new Date(item.completedAtUtc).toLocaleString()}</td><td>{item.patientName || 'Walk-in'}</td><td>{item.cashierName}</td><td>{money(item.grossMinor)}</td><td>{money(item.returnsMinor)}</td><td>{money(item.netMinor)}</td><td>{money(item.estimatedProfitMinor)}</td></tr>)}</tbody></table>{report.sales.length === 0 && <p className="table-message">No completed sales in this period.</p>}</div></section>
      <section className="sales-detail"><h3>Executed returns detail</h3><div className="table-wrap"><table><thead><tr><th>Receipt</th><th>Executed</th><th>Reason</th><th>Cashier</th><th>Method</th><th>Reference</th><th>Refund</th></tr></thead><tbody>{report.returns.map((item) => <tr key={item.returnId}><td>{item.receiptNumber}</td><td>{new Date(item.executedAtUtc).toLocaleString()}</td><td>{item.reason}</td><td>{item.executedBy}</td><td>{methodLabels[item.refundMethod] || item.refundMethod}</td><td>{item.reference || '—'}</td><td>{money(item.refundMinor)}</td></tr>)}</tbody></table>{report.returns.length === 0 && <p className="table-message">No returns executed in this period.</p>}</div></section>
      {inventory && <section className="operational-report"><h2>Current inventory health</h2><div className="metric-grid"><article><span>Stock cost value</span><strong>{money(inventory.inventoryCostMinor)}</strong><small>{inventory.batchCount} stocked batches</small></article><article><span>Potential retail</span><strong>{money(inventory.potentialRetailMinor)}</strong><small>At current batch prices</small></article><article className="primary-metric"><span>Potential margin</span><strong>{money(inventory.potentialMarginMinor)}</strong><small>Before operating costs</small></article><article><span>Expired stock cost</span><strong>{money(inventory.expiredCostMinor)}</strong><small>Requires attention</small></article></div>
        <div className="report-columns"><section><h3>Low-stock medicines</h3><div className="table-wrap"><table><thead><tr><th>Medicine</th><th>On hand</th><th>Reserved</th><th>Available</th><th>Reorder level</th></tr></thead><tbody>{inventory.lowStockItems.map((item) => <tr key={item.medicineId}><td>{item.medicineName}<span className="cell-note">{item.strength || '—'}</span></td><td>{item.quantityOnHand}</td><td>{item.reservedQuantity}</td><td>{item.availableQuantity}</td><td>{item.reorderLevel}</td></tr>)}</tbody></table>{inventory.lowStockItems.length === 0 && <p className="table-message">No medicines are below their reorder level.</p>}</div></section>
        <section><h3>Expiry risk — next 90 days</h3><div className="table-wrap"><table><thead><tr><th>Medicine</th><th>Batch</th><th>Expiry</th><th>Quantity</th><th>Cost value</th></tr></thead><tbody>{inventory.expiryRiskItems.map((item) => <tr key={item.batchId}><td>{item.medicineName}</td><td>{item.batchNumber}</td><td><span className={item.isExpired ? 'pill danger' : 'pill warning'}>{item.expiryDate}</span></td><td>{item.quantityOnHand}</td><td>{money(item.costValueMinor)}</td></tr>)}</tbody></table>{inventory.expiryRiskItems.length === 0 && <p className="table-message">No stocked batches expire within 90 days.</p>}</div></section></div>
      </section>}
      <footer className="report-note">Estimated profit uses the purchase cost saved against each sold batch. Tax is excluded until the pharmacy’s tax requirements are approved.</footer>
    </div>}
  </section>
}
