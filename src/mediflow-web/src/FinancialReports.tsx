import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { reportsApi, type FinancialReport, type InventoryReport } from './api'
import { downloadCsv, type CsvValue } from './csv'
import { expiryPillClass, expiryStatus } from './expiry'

const today = () => {
  const value = new Date()
  value.setMinutes(value.getMinutes() - value.getTimezoneOffset())
  return value.toISOString().slice(0, 10)
}
const methodLabels: Record<string, string> = {
  Cash: 'Cash',
  Card: 'Card',
  BankTransfer: 'Bank transfer',
  MobilePayment: 'Mobile payment',
  CustomerCredit: 'Customer credit',
}
type ExportKind =
  | 'financial-summary'
  | 'product-sections'
  | 'payment-methods'
  | 'daily-totals'
  | 'completed-sales'
  | 'returns'
  | 'inventory-summary'
  | 'low-stock'
  | 'expiry-risk'

export function FinancialReports() {
  const [from, setFrom] = useState(today())
  const [to, setTo] = useState(today())
  const [report, setReport] = useState<FinancialReport | null>(null)
  const [inventory, setInventory] = useState<InventoryReport | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [exportKind, setExportKind] = useState<ExportKind>('financial-summary')
  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const [financial, operational] = await Promise.all([
        reportsApi.financial(from, to),
        reportsApi.inventory(),
      ])
      setReport(financial)
      setInventory(operational)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load the reports.')
    } finally {
      setLoading(false)
    }
  }, [from, to])
  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])
  const money = (minor: number) => `${(minor / 100).toFixed(2)} ${report?.currency || 'ETB'}`

  function applyDates(event: FormEvent) {
    event.preventDefault()
    void load()
  }
  function exportCsv() {
    if (!report) return
    const amount = (minor: number) => (minor / 100).toFixed(2)
    let headers: string[] = []
    let rows: CsvValue[][] = []
    let name = exportKind
    if (exportKind === 'financial-summary') {
      headers = ['Metric', 'Value', 'Unit']
      rows = [
        ['Period from', report.from, 'date'],
        ['Period to', report.to, 'date'],
        ['Completed sales', report.saleCount, 'count'],
        ['Gross sales', amount(report.grossSalesMinor), report.currency],
        ['Returns', amount(report.returnsMinor), report.currency],
        ['Net revenue', amount(report.netRevenueMinor), report.currency],
        ['Cash collected', amount(report.cashCollectedMinor), report.currency],
        ['Outstanding credit', amount(report.outstandingCreditMinor), report.currency],
        ['Estimated cost', amount(report.estimatedCostMinor), report.currency],
        ['Estimated gross profit', amount(report.estimatedGrossProfitMinor), report.currency],
      ]
    } else if (exportKind === 'product-sections') {
      headers = [
        'Product section',
        `Gross sales (${report.currency})`,
        `Returns (${report.currency})`,
        `Net revenue (${report.currency})`,
      ]
      rows = (report.productKinds ?? []).map((item) => [
        item.productKind === 'Cosmetic' ? 'Cosmetics' : 'Medicines',
        amount(item.grossSalesMinor),
        amount(item.returnsMinor),
        amount(item.netRevenueMinor),
      ])
    } else if (exportKind === 'payment-methods') {
      headers = [
        'Method',
        `Received (${report.currency})`,
        `Refunded (${report.currency})`,
        `Net collected (${report.currency})`,
      ]
      rows = report.paymentMethods.map((item) => [
        methodLabels[item.method] || item.method,
        amount(item.receivedMinor),
        amount(item.refundedMinor),
        amount(item.netCollectedMinor),
      ])
    } else if (exportKind === 'daily-totals') {
      headers = [
        'Date',
        'Completed sales',
        `Gross sales (${report.currency})`,
        `Returns (${report.currency})`,
        `Net revenue (${report.currency})`,
      ]
      rows = report.dailyTotals.map((item) => [
        item.date,
        item.saleCount,
        amount(item.grossSalesMinor),
        amount(item.returnsMinor),
        amount(item.netRevenueMinor),
      ])
    } else if (exportKind === 'completed-sales') {
      headers = [
        'Receipt',
        'Completed at (UTC)',
        'Customer',
        'Cashier',
        `Gross (${report.currency})`,
        `Returns (${report.currency})`,
        `Net (${report.currency})`,
        `Estimated cost (${report.currency})`,
        `Estimated profit (${report.currency})`,
      ]
      rows = report.sales.map((item) => [
        item.receiptNumber,
        item.completedAtUtc,
        item.patientName || 'Walk-in customer',
        item.cashierName,
        amount(item.grossMinor),
        amount(item.returnsMinor),
        amount(item.netMinor),
        amount(item.estimatedCostMinor),
        amount(item.estimatedProfitMinor),
      ])
    } else if (exportKind === 'returns') {
      headers = [
        'Receipt',
        'Completed at (UTC)',
        'Reason',
        'Cashier',
        'Refund method',
        'Reference',
        `Refund (${report.currency})`,
      ]
      rows = report.returns.map((item) => [
        item.receiptNumber,
        item.executedAtUtc,
        item.reason,
        item.executedBy,
        methodLabels[item.refundMethod] || item.refundMethod,
        item.reference,
        amount(item.refundMinor),
      ])
    } else if (inventory && exportKind === 'inventory-summary') {
      headers = ['Metric', 'Value', 'Unit']
      rows = [
        ['Generated at', inventory.generatedAtUtc, 'UTC'],
        ['Products', inventory.medicineCount, 'count'],
        ['Stocked batches', inventory.batchCount, 'count'],
        ['Units on hand', inventory.totalUnitsOnHand, 'units'],
        ['Inventory cost', amount(inventory.inventoryCostMinor), inventory.currency],
        ['Potential retail', amount(inventory.potentialRetailMinor), inventory.currency],
        ['Potential margin', amount(inventory.potentialMarginMinor), inventory.currency],
        ['Expired stock cost', amount(inventory.expiredCostMinor), inventory.currency],
      ]
    } else if (inventory && exportKind === 'low-stock') {
      headers = ['Product', 'Strength', 'On hand', 'Reserved', 'Available', 'Reorder level']
      rows = inventory.lowStockItems.map((item) => [
        item.medicineName,
        item.strength,
        item.quantityOnHand,
        item.reservedQuantity,
        item.availableQuantity,
        item.reorderLevel,
      ])
    } else if (inventory && exportKind === 'expiry-risk') {
      headers = [
        'Product',
        'Batch',
        'Expiry date',
        'Priority',
        'Days remaining',
        'On hand',
        `Cost value (${inventory.currency})`,
        `Retail value (${inventory.currency})`,
        'Expired',
      ]
      rows = inventory.expiryRiskItems.map((item) => [
        item.medicineName,
        item.batchNumber,
        item.expiryDate,
        expiryStatus(item.expiryDate).label,
        expiryStatus(item.expiryDate).daysRemaining,
        item.quantityOnHand,
        amount(item.costValueMinor),
        amount(item.retailValueMinor),
        item.isExpired,
      ])
    }
    downloadCsv(
      `mediflow-${name}-${exportKind.startsWith('inventory') || exportKind === 'low-stock' || exportKind === 'expiry-risk' ? today() : `${report.from}-to-${report.to}`}.csv`,
      headers,
      rows,
    )
  }
  return (
    <section className="financial-report" aria-labelledby="reports-title">
      <div className="section-heading no-print">
        <div>
          <p className="eyebrow">Administration</p>
          <h2 id="reports-title">Financial and inventory reports</h2>
        </div>
        <button
          className="secondary-button"
          disabled={!report}
          type="button"
          onClick={() => window.print()}
        >
          Print report
        </button>
      </div>
      <form className="report-filters no-print" onSubmit={applyDates}>
        <label>
          From
          <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
        </label>
        <label>
          To
          <input type="date" value={to} onChange={(event) => setTo(event.target.value)} />
        </label>
        <button className="primary-button compact" type="submit">
          Apply dates
        </button>
      </form>
      <div className="csv-toolbar no-print">
        <label>
          CSV report
          <select
            value={exportKind}
            onChange={(event) => setExportKind(event.target.value as ExportKind)}
          >
            <option value="financial-summary">Financial summary</option>
            <option value="payment-methods">Collections by method</option>
            <option value="daily-totals">Daily totals</option>
            <option value="product-sections">Medicines and cosmetics</option>
            <option value="completed-sales">Completed sales details</option>
            <option value="returns">Completed returns details</option>
            <option value="inventory-summary">Inventory summary</option>
            <option value="low-stock">Low-stock products</option>
            <option value="expiry-risk">Expiry risk</option>
          </select>
        </label>
        <button
          className="secondary-button"
          disabled={
            !report ||
            (!inventory && ['inventory-summary', 'low-stock', 'expiry-risk'].includes(exportKind))
          }
          onClick={exportCsv}
          type="button"
        >
          Download CSV
        </button>
        <small>Opens in Excel</small>
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {loading && <p className="table-message">Calculating report…</p>}
      {report && !loading && (
        <div className="report-print-area">
          <header className="report-print-header">
            <p className="eyebrow">MediFlow</p>
            <h2>Financial summary</h2>
            <p>
              {report.from} through {report.to} · Generated {new Date().toLocaleString()}
            </p>
          </header>
          <div className="metric-grid">
            <article>
              <span>Gross sales</span>
              <strong>{money(report.grossSalesMinor)}</strong>
              <small>
                {report.saleCount} {report.saleCount === 1 ? 'completed sale' : 'completed sales'}
              </small>
            </article>
            <article>
              <span>Returns</span>
              <strong>{money(report.returnsMinor)}</strong>
              <small>Completed refunds</small>
            </article>
            <article className="primary-metric">
              <span>Net revenue</span>
              <strong>{money(report.netRevenueMinor)}</strong>
              <small>Gross sales less returns</small>
            </article>
            <article>
              <span>Cash collected</span>
              <strong>{money(report.cashCollectedMinor)}</strong>
              <small>Excludes customer credit</small>
            </article>
            <article>
              <span>Outstanding credit</span>
              <strong>{money(report.outstandingCreditMinor)}</strong>
              <small>Balance at end date</small>
            </article>
            <article>
              <span>Estimated cost</span>
              <strong>{money(report.estimatedCostMinor)}</strong>
              <small>Recorded batch purchase costs</small>
            </article>
            <article className="primary-metric">
              <span>Estimated gross profit</span>
              <strong>{money(report.estimatedGrossProfitMinor)}</strong>
              <small>Net revenue less estimated cost</small>
            </article>
          </div>
          {!!report.productKinds?.length && (
            <section>
              <h3>Revenue by product section</h3>
              <p className="muted">
                Mixed receipts are split by their product lines. Returns use their completion date.
              </p>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Section</th>
                      <th>Gross sales</th>
                      <th>Returns</th>
                      <th>Net revenue</th>
                    </tr>
                  </thead>
                  <tbody>
                    {report.productKinds.map((item) => (
                      <tr key={item.productKind}>
                        <td>{item.productKind === 'Cosmetic' ? 'Cosmetics' : 'Medicines'}</td>
                        <td>{money(item.grossSalesMinor)}</td>
                        <td>{money(item.returnsMinor)}</td>
                        <td>{money(item.netRevenueMinor)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </section>
          )}
          <div className="report-columns">
            <section>
              <h3>Collections by method</h3>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Method</th>
                      <th>Received</th>
                      <th>Refunded</th>
                      <th>Net</th>
                    </tr>
                  </thead>
                  <tbody>
                    {report.paymentMethods.map((item) => (
                      <tr key={item.method}>
                        <td>{methodLabels[item.method] || item.method}</td>
                        <td>{money(item.receivedMinor)}</td>
                        <td>{money(item.refundedMinor)}</td>
                        <td>
                          <strong>{money(item.netCollectedMinor)}</strong>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
                {report.paymentMethods.length === 0 && (
                  <p className="table-message">No payments in this period.</p>
                )}
              </div>
            </section>
            <section>
              <h3>Daily totals</h3>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Date</th>
                      <th>Sales</th>
                      <th>Gross</th>
                      <th>Returns</th>
                      <th>Net</th>
                    </tr>
                  </thead>
                  <tbody>
                    {report.dailyTotals.map((item) => (
                      <tr key={item.date}>
                        <td>{item.date}</td>
                        <td>{item.saleCount}</td>
                        <td>{money(item.grossSalesMinor)}</td>
                        <td>{money(item.returnsMinor)}</td>
                        <td>
                          <strong>{money(item.netRevenueMinor)}</strong>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </section>
          </div>
          <section className="sales-detail">
            <h3>Completed sales details</h3>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Receipt</th>
                    <th>Completed</th>
                    <th>Customer</th>
                    <th>Cashier</th>
                    <th>Gross</th>
                    <th>Returns</th>
                    <th>Net</th>
                    <th>Estimated profit</th>
                  </tr>
                </thead>
                <tbody>
                  {report.sales.map((item) => (
                    <tr key={item.saleId}>
                      <td>{item.receiptNumber}</td>
                      <td>{new Date(item.completedAtUtc).toLocaleString()}</td>
                      <td>{item.patientName || 'Walk-in customer'}</td>
                      <td>{item.cashierName}</td>
                      <td>{money(item.grossMinor)}</td>
                      <td>{money(item.returnsMinor)}</td>
                      <td>{money(item.netMinor)}</td>
                      <td>{money(item.estimatedProfitMinor)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {report.sales.length === 0 && (
                <p className="table-message">No completed sales in this period.</p>
              )}
            </div>
          </section>
          <section className="sales-detail">
            <h3>Completed returns details</h3>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Receipt</th>
                    <th>Completed</th>
                    <th>Reason</th>
                    <th>Cashier</th>
                    <th>Method</th>
                    <th>Reference</th>
                    <th>Refund</th>
                  </tr>
                </thead>
                <tbody>
                  {report.returns.map((item) => (
                    <tr key={item.returnId}>
                      <td>{item.receiptNumber}</td>
                      <td>{new Date(item.executedAtUtc).toLocaleString()}</td>
                      <td>{item.reason}</td>
                      <td>{item.executedBy}</td>
                      <td>{methodLabels[item.refundMethod] || item.refundMethod}</td>
                      <td>{item.reference || '—'}</td>
                      <td>{money(item.refundMinor)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {report.returns.length === 0 && (
                <p className="table-message">No refunds were completed in this period.</p>
              )}
            </div>
          </section>
          {inventory && (
            <section className="operational-report">
              <h2>Current inventory health</h2>
              <div className="metric-grid">
                <article>
                  <span>Stock cost value</span>
                  <strong>{money(inventory.inventoryCostMinor)}</strong>
                  <small>
                    {inventory.batchCount}{' '}
                    {inventory.batchCount === 1 ? 'stocked batch' : 'stocked batches'}
                  </small>
                </article>
                <article>
                  <span>Potential retail</span>
                  <strong>{money(inventory.potentialRetailMinor)}</strong>
                  <small>At current batch prices</small>
                </article>
                <article className="primary-metric">
                  <span>Potential margin</span>
                  <strong>{money(inventory.potentialMarginMinor)}</strong>
                  <small>Before operating costs</small>
                </article>
                <article>
                  <span>Expired stock cost</span>
                  <strong>{money(inventory.expiredCostMinor)}</strong>
                  <small>Requires attention</small>
                </article>
              </div>
              <div className="report-columns">
                <section>
                  <h3>Low-stock products</h3>
                  <div className="table-wrap">
                    <table>
                      <thead>
                        <tr>
                          <th>Product</th>
                          <th>On hand</th>
                          <th>Reserved</th>
                          <th>Available</th>
                          <th>Reorder level</th>
                        </tr>
                      </thead>
                      <tbody>
                        {inventory.lowStockItems.map((item) => (
                          <tr key={item.medicineId}>
                            <td>
                              {item.medicineName}
                              <span className="cell-note">{item.strength || '—'}</span>
                            </td>
                            <td>{item.quantityOnHand}</td>
                            <td>{item.reservedQuantity}</td>
                            <td>{item.availableQuantity}</td>
                            <td>{item.reorderLevel}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                    {inventory.lowStockItems.length === 0 && (
                      <p className="table-message">
                        No products are at or below their reorder level.
                      </p>
                    )}
                  </div>
                </section>
                <section>
                  <h3>Expiry risk — next 90 days</h3>
                  <div className="table-wrap">
                    <table>
                      <thead>
                        <tr>
                          <th>Product</th>
                          <th>Batch</th>
                          <th>Expiry</th>
                          <th>Quantity</th>
                          <th>Cost value</th>
                        </tr>
                      </thead>
                      <tbody>
                        {inventory.expiryRiskItems.map((item) => {
                          const status = expiryStatus(item.expiryDate)
                          return (
                            <tr className={`expiry-row ${status.priority}`} key={item.batchId}>
                              <td>{item.medicineName}</td>
                              <td>{item.batchNumber}</td>
                              <td>
                                <span className="expiry-date">{item.expiryDate}</span>
                                <span className={`pill ${expiryPillClass(status.priority)}`}>
                                  {status.label} · {status.detail}
                                </span>
                              </td>
                              <td>{item.quantityOnHand}</td>
                              <td>{money(item.costValueMinor)}</td>
                            </tr>
                          )
                        })}
                      </tbody>
                    </table>
                    {inventory.expiryRiskItems.length === 0 && (
                      <p className="table-message">
                        No stocked batches are expired or due to expire within 90 days.
                      </p>
                    )}
                  </div>
                </section>
              </div>
            </section>
          )}
          <footer className="report-note">
            Estimated profit uses the purchase cost saved against each sold batch. Tax is excluded
            until the pharmacy’s tax requirements are approved.
          </footer>
        </div>
      )}
    </section>
  )
}
