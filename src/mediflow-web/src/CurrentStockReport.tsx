import { useCallback, useEffect, useState } from 'react'
import { reportsApi, type CurrentStockReport as StockReport } from './api'
import { downloadCsv } from './csv'

const sectionName = (kind: string) => (kind === 'Cosmetic' ? 'Cosmetics' : 'Medicines')

export function CurrentStockReport() {
  const [report, setReport] = useState<StockReport | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [section, setSection] = useState('All')
  const [search, setSearch] = useState('')
  const [includeZero, setIncludeZero] = useState(false)
  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    setReport(null)
    try {
      setReport(await reportsApi.stock())
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load current stock.')
    } finally {
      setLoading(false)
    }
  }, [])
  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])
  const query = search.trim().toLowerCase()
  const rows = (report?.rows ?? []).filter(
    (row) =>
      (section === 'All' || row.productKind === section) &&
      (includeZero || row.quantityOnHand !== 0) &&
      (!query ||
        `${row.productName} ${row.strength ?? ''} ${row.batchNumber}`
          .toLowerCase()
          .includes(query)),
  )
  const cost = rows.reduce((total, row) => total + row.stockValueMinor, 0)
  const retail = rows.reduce((total, row) => total + row.retailValueMinor, 0)
  const money = (minor: number) => `${(minor / 100).toFixed(2)} ${report?.currency ?? 'ETB'}`
  const scope = section === 'All' ? 'Medicines and cosmetics' : sectionName(section)
  function exportCsv() {
    if (!report) return
    downloadCsv(
      `mediflow-current-stock-${report.generatedAtUtc.slice(0, 10)}.csv`,
      [
        'Product',
        'Section',
        'Strength',
        'Selling unit',
        'Batch',
        'Expiry date',
        'On hand',
        'Reserved',
        'Available',
        `Unit cost (${report.currency})`,
        `Selling price (${report.currency})`,
        `Stock value (${report.currency})`,
        `Retail value (${report.currency})`,
        'Expired',
        'Active',
        'Snapshot (UTC)',
      ],
      rows.map((row) => [
        row.productName,
        sectionName(row.productKind),
        row.strength,
        row.sellingUnit,
        row.batchNumber,
        row.expiryDate,
        row.quantityOnHand,
        row.reservedQuantity,
        row.availableQuantity,
        (row.unitCostMinor / 100).toFixed(2),
        (row.sellingPriceMinor / 100).toFixed(2),
        (row.stockValueMinor / 100).toFixed(2),
        (row.retailValueMinor / 100).toFixed(2),
        row.isExpired,
        row.isActive,
        report.generatedAtUtc,
      ]),
    )
  }
  return (
    <section aria-labelledby="stock-report-title">
      <div className="section-heading no-print">
        <div>
          <p className="eyebrow">Administration</p>
          <h2 id="stock-report-title">Current stock report</h2>
        </div>
        <div className="stock-report-actions">
          <button
            className="secondary-button"
            type="button"
            onClick={() => void load()}
            disabled={loading}
          >
            Refresh stock
          </button>
          <button
            className="secondary-button"
            type="button"
            onClick={exportCsv}
            disabled={!report || loading}
          >
            Download CSV
          </button>
          <button
            className="primary-button"
            type="button"
            onClick={() => window.print()}
            disabled={!report || loading}
          >
            Print stock report
          </button>
        </div>
      </div>
      <div className="report-filters no-print">
        <label>
          Product section
          <select value={section} onChange={(event) => setSection(event.target.value)}>
            <option value="All">All products</option>
            <option value="Medicine">Medicines</option>
            <option value="Cosmetic">Cosmetics</option>
          </select>
        </label>
        <label>
          Search products or batches
          <input type="search" value={search} onChange={(event) => setSearch(event.target.value)} />
        </label>
        <label className="checkbox-label">
          <input
            type="checkbox"
            checked={includeZero}
            onChange={(event) => setIncludeZero(event.target.checked)}
          />
          Include zero-stock batches
        </label>
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {loading && <p className="table-message">Loading current stock…</p>}
      {report && !loading && (
        <div className="report-print-area current-stock-print">
          <header className="stock-report-header">
            <p className="eyebrow">MediFlow</p>
            <h2>Current stock report</h2>
            <p>
              {scope} ·{' '}
              {new Date(report.generatedAtUtc).toLocaleString('en-GB', {
                timeZone: 'Africa/Addis_Ababa',
              })}{' '}
              (Ethiopia time)
            </p>
            <p>
              {includeZero ? 'Includes zero-stock batches' : 'Excludes zero-stock batches'}
              {query ? ` · Search: ${search.trim()}` : ''}
            </p>
          </header>
          <div className="metric-grid">
            <article>
              <span>Products</span>
              <strong>{new Set(rows.map((row) => row.productId)).size}</strong>
            </article>
            <article>
              <span>Batches</span>
              <strong>{rows.length}</strong>
            </article>
            <article>
              <span>Stock cost value</span>
              <strong>{money(cost)}</strong>
            </article>
            <article>
              <span>Potential retail value</span>
              <strong>{money(retail)}</strong>
            </article>
          </div>
          <div className="table-wrap stock-report-table">
            <table>
              <thead>
                <tr>
                  <th>Product / section</th>
                  <th>Unit</th>
                  <th>Batch</th>
                  <th>Expiry</th>
                  <th>On hand</th>
                  <th>Reserved</th>
                  <th>Available</th>
                  <th>Unit cost</th>
                  <th>Selling price</th>
                  <th>Stock value</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <tr key={row.batchId}>
                    <td>
                      {row.productName}
                      {row.strength && <span className="cell-note">{row.strength}</span>}
                      <span className="cell-note">
                        {sectionName(row.productKind)}
                        {!row.isActive ? ' · Inactive' : ''}
                      </span>
                    </td>
                    <td>{row.sellingUnit}</td>
                    <td>{row.batchNumber}</td>
                    <td>
                      {row.expiryDate}
                      {row.isExpired && <span className="cell-note">Expired</span>}
                    </td>
                    <td>{row.quantityOnHand}</td>
                    <td>{row.reservedQuantity}</td>
                    <td>{row.availableQuantity}</td>
                    <td>{money(row.unitCostMinor)}</td>
                    <td>{money(row.sellingPriceMinor)}</td>
                    <td>{money(row.stockValueMinor)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {rows.length === 0 && <p className="table-message">No batches match these filters.</p>}
          <p className="report-note">
            Quantities use each product’s selling unit. Available means on hand less reserved;
            expired and inactive products cannot be sold. This is a current snapshot, not a
            historical stock balance. Print and CSV use the displayed filters.
          </p>
        </div>
      )}
    </section>
  )
}
