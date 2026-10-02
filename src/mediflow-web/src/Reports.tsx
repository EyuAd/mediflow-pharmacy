import { useState } from 'react'
import { FinancialReports } from './FinancialReports'
import { CurrentStockReport } from './CurrentStockReport'

export function Reports() {
  const [view, setView] = useState<'financial' | 'stock'>('financial')
  return (
    <>
      <div className="report-view-tabs no-print" aria-label="Report selection">
        <button
          className="secondary-button"
          type="button"
          aria-pressed={view === 'financial'}
          onClick={() => setView('financial')}
        >
          Financial and inventory summary
        </button>
        <button
          className="secondary-button"
          type="button"
          aria-pressed={view === 'stock'}
          onClick={() => setView('stock')}
        >
          Current stock
        </button>
      </div>
      {view === 'stock' ? <CurrentStockReport /> : <FinancialReports />}
    </>
  )
}
