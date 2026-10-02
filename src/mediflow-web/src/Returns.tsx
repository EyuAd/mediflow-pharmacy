import { useCallback, useEffect, useRef, useState } from 'react'
import { returnsApi, type ReturnableSaleSummary, type SaleReturnSummary } from './api'
import { paymentReference } from './paymentReference'

const refundMethods = [
  ['Cash', 'Cash'],
  ['Card', 'Card'],
  ['BankTransfer', 'Bank transfer'],
  ['MobilePayment', 'Mobile payment'],
  ['CustomerCredit', 'Customer credit'],
]

export function Returns({ canApprove, canExecute }: { canApprove: boolean; canExecute: boolean }) {
  const [sales, setSales] = useState<ReturnableSaleSummary[]>([])
  const [approved, setApproved] = useState<SaleReturnSummary[]>([])
  const [quantities, setQuantities] = useState<Record<string, string>>({})
  const [reasons, setReasons] = useState<Record<string, string>>({})
  const [refundMethodsById, setRefundMethodsById] = useState<Record<string, string>>({})
  const [references, setReferences] = useState<Record<string, string>>({})
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const keys = useRef<Record<string, string>>({})

  const load = useCallback(async () => {
    try {
      const [eligible, pending] = await Promise.all([
        canApprove ? returnsApi.listEligibleSales() : Promise.resolve([]),
        canExecute ? returnsApi.listApproved() : Promise.resolve([]),
      ])
      setSales(eligible)
      setApproved(pending)
      setError('')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load returns.')
    }
  }, [canApprove, canExecute])
  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])

  async function approveReturn(sale: ReturnableSaleSummary) {
    setSaving(true)
    setError('')
    setSuccess('')
    try {
      const items = sale.items
        .map((item) => ({
          saleItemId: item.saleItemId,
          quantity: Number(quantities[item.saleItemId] || 0),
        }))
        .filter((item) => item.quantity > 0)
      await returnsApi.approve({ saleId: sale.saleId, reason: reasons[sale.saleId] || '', items })
      setSuccess('Return approved and sent to the cashier for a refund.')
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not approve the return.')
    } finally {
      setSaving(false)
    }
  }

  async function executeReturn(item: SaleReturnSummary) {
    setSaving(true)
    setError('')
    setSuccess('')
    try {
      keys.current[item.id] ??= paymentReference()
      await returnsApi.execute(item.id, {
        idempotencyKey: keys.current[item.id],
        refundMethod: refundMethodsById[item.id] || 'Cash',
        reference: references[item.id] || null,
      })
      delete keys.current[item.id]
      setSuccess('Refund completed and returned quantities restored to their original batches.')
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not complete the refund.')
    } finally {
      setSaving(false)
    }
  }

  return (
    <section aria-labelledby="returns-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Returns and refunds</p>
          <h2 id="returns-title">Sales returns</h2>
        </div>
        <span className="count-chip">{approved.length} awaiting refund</span>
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
      {canApprove && (
        <div className="returns-section">
          <h3>Approve a return</h3>
          <p className="muted">
            Select quantities from a completed receipt. Previously returned quantities are excluded.
          </p>
          <div className="return-grid">
            {sales.map((sale) => (
              <article className="return-card" key={sale.saleId}>
                <div className="return-card-header">
                  <div>
                    <strong>{sale.receiptNumber}</strong>
                    <small>
                      {sale.patientName || 'Walk-in customer'} ·{' '}
                      {new Date(sale.completedAtUtc).toLocaleString()}
                    </small>
                  </div>
                  <strong>
                    {(sale.totalMinor / 100).toFixed(2)} {sale.currency}
                  </strong>
                </div>
                {sale.items.map((item) => (
                  <label className="return-line" key={item.saleItemId}>
                    <span>
                      {item.medicineName}
                      <small>
                        Sold {item.soldQuantity} · returnable {item.returnableQuantity}
                      </small>
                    </span>
                    <input
                      aria-label={`Return quantity for ${item.medicineName}`}
                      max={item.returnableQuantity}
                      min="0"
                      step="0.001"
                      type="number"
                      value={quantities[item.saleItemId] || '0'}
                      onChange={(event) =>
                        setQuantities((current) => ({
                          ...current,
                          [item.saleItemId]: event.target.value,
                        }))
                      }
                    />
                  </label>
                ))}
                <label>
                  Approval reason
                  <textarea
                    required
                    minLength={3}
                    maxLength={1000}
                    value={reasons[sale.saleId] || ''}
                    onChange={(event) =>
                      setReasons((current) => ({ ...current, [sale.saleId]: event.target.value }))
                    }
                  />
                </label>
                <button
                  className="primary-button compact"
                  disabled={
                    saving ||
                    !(reasons[sale.saleId] || '').trim() ||
                    !sale.items.some((item) => Number(quantities[item.saleItemId] || 0) > 0)
                  }
                  type="button"
                  onClick={() => void approveReturn(sale)}
                >
                  Approve return
                </button>
              </article>
            ))}
          </div>
          {sales.length === 0 && (
            <p className="table-message">No completed sales have returnable items.</p>
          )}
        </div>
      )}
      {canExecute && (
        <div className="returns-section">
          <h3>Approved refunds</h3>
          <p className="muted">
            Confirm the refund method to complete the refund and return the quantities to their
            original batches.
          </p>
          <div className="return-grid">
            {approved.map((item) => {
              const method = refundMethodsById[item.id] || 'Cash'
              return (
                <article className="return-card" key={item.id}>
                  <div className="return-card-header">
                    <div>
                      <strong>{item.receiptNumber}</strong>
                      <small>Approved by {item.approvedBy}</small>
                    </div>
                    <strong>
                      {(item.refundTotalMinor / 100).toFixed(2)} {item.currency}
                    </strong>
                  </div>
                  <p>{item.reason}</p>
                  <ul>
                    {item.items.map((line) => (
                      <li key={line.saleItemId}>
                        {line.medicineName} × {line.quantity}
                      </li>
                    ))}
                  </ul>
                  <div className="refund-fields">
                    <label>
                      Refund method
                      <select
                        value={method}
                        onChange={(event) =>
                          setRefundMethodsById((current) => ({
                            ...current,
                            [item.id]: event.target.value,
                          }))
                        }
                      >
                        {refundMethods.map(([value, label]) => (
                          <option key={value} value={value}>
                            {label}
                          </option>
                        ))}
                      </select>
                    </label>
                    {method !== 'Cash' && (
                      <label>
                        Reference
                        <input
                          required
                          value={references[item.id] || ''}
                          onChange={(event) =>
                            setReferences((current) => ({
                              ...current,
                              [item.id]: event.target.value,
                            }))
                          }
                        />
                      </label>
                    )}
                  </div>
                  <button
                    className="primary-button compact"
                    disabled={saving || (method !== 'Cash' && !(references[item.id] || '').trim())}
                    type="button"
                    onClick={() => void executeReturn(item)}
                  >
                    Complete refund
                  </button>
                </article>
              )
            })}
          </div>
          {approved.length === 0 && (
            <p className="table-message">No approved returns are awaiting a refund.</p>
          )}
        </div>
      )}
    </section>
  )
}
