import { useCallback, useEffect, useRef, useState } from 'react'
import { salesApi, type ReceiptDetails, type SaleSummary } from './api'
import { paymentReference } from './paymentReference'
import { moneyMinor } from './invoiceImport'

type PaymentLine = { method: string; amount: string; reference: string }
const paymentMethods = [
  ['Cash', 'Cash'],
  ['Card', 'Card'],
  ['BankTransfer', 'Bank transfer'],
  ['MobilePayment', 'Mobile payment'],
  ['CustomerCredit', 'Customer credit'],
]

export function CashierQueue() {
  const [sales, setSales] = useState<SaleSummary[]>([])
  const [paymentLines, setPaymentLines] = useState<Record<string, PaymentLine[]>>({})
  const [receipt, setReceipt] = useState<ReceiptDetails | null>(null)
  const [processingId, setProcessingId] = useState('')
  const [error, setError] = useState('')
  const completionKeys = useRef<Record<string, string>>({})
  const load = useCallback(async () => {
    try {
      const queued = await salesApi.listQueue()
      setSales(queued)
      setError('')
      setPaymentLines((current) => {
        const next = { ...current }
        queued.forEach((sale) => {
          next[sale.id] ??= [
            { method: 'Cash', amount: (sale.totalMinor / 100).toFixed(2), reference: '' },
          ]
        })
        return next
      })
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load the cashier queue.')
    }
  }, [])
  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    const interval = window.setInterval(() => void load(), 10_000)
    return () => {
      window.clearTimeout(timer)
      window.clearInterval(interval)
    }
  }, [load])

  function updatePayment(saleId: string, index: number, changes: Partial<PaymentLine>) {
    setPaymentLines((current) => ({
      ...current,
      [saleId]: current[saleId].map((line, lineIndex) =>
        lineIndex === index ? { ...line, ...changes } : line,
      ),
    }))
  }

  async function completePayment(sale: SaleSummary) {
    setProcessingId(sale.id)
    setError('')
    try {
      const payments = paymentLines[sale.id].map((line) => {
        const amountMinor = moneyMinor(line.amount)
        if (amountMinor === null || amountMinor <= 0)
          throw new Error('Enter a positive payment amount with no more than two decimal places.')
        return { method: line.method, amountMinor, reference: line.reference || null }
      })
      completionKeys.current[sale.id] ??= paymentReference()
      const completed = await salesApi.completePayment(sale.id, {
        idempotencyKey: completionKeys.current[sale.id],
        payments,
      })
      setReceipt(completed)
      delete completionKeys.current[sale.id]
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not complete the payment.')
    } finally {
      setProcessingId('')
    }
  }

  if (receipt) return <Receipt receipt={receipt} onClose={() => setReceipt(null)} />
  return (
    <section aria-labelledby="queue-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Payment desk</p>
          <h2 id="queue-title">Cashier queue</h2>
        </div>
        <button className="secondary-button" type="button" onClick={() => void load()}>
          Refresh
        </button>
      </div>
      <p className="muted">
        Confirm the payment details to complete the sale and prepare the receipt.
      </p>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      <div className="queue-grid">
        {sales.map((sale) => {
          const lines = paymentLines[sale.id] || []
          const enteredMinor = lines.reduce(
            (total, line) => total + (moneyMinor(line.amount) ?? NaN),
            0,
          )
          return (
            <article className="queue-card payment-card" key={sale.id}>
              <div>
                <span className="pill active">Ready for payment</span>
                <strong>
                  {(sale.totalMinor / 100).toFixed(2)} {sale.currency}
                </strong>
              </div>
              <p>
                {sale.patientName || 'Walk-in customer'} · Prepared by {sale.pharmacistName}
              </p>
              <ul>
                {sale.items.map((item) => (
                  <li key={item.id}>
                    <span>
                      {item.medicineName} × {item.quantity}
                    </span>
                    <span>
                      {(item.lineTotalMinor / 100).toFixed(2)} {sale.currency}
                    </span>
                  </li>
                ))}
              </ul>
              <div className="payment-lines">
                {lines.map((line, index) => (
                  <div className="payment-line" key={index}>
                    <label>
                      Method
                      <select
                        value={line.method}
                        onChange={(event) =>
                          updatePayment(sale.id, index, { method: event.target.value })
                        }
                      >
                        {paymentMethods.map(([value, label]) => (
                          <option key={value} value={value}>
                            {label}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label>
                      Amount
                      <input
                        min="0.01"
                        step="0.01"
                        type="number"
                        value={line.amount}
                        onChange={(event) =>
                          updatePayment(sale.id, index, { amount: event.target.value })
                        }
                      />
                    </label>
                    {line.method !== 'Cash' && (
                      <label>
                        Reference
                        <input
                          required
                          value={line.reference}
                          onChange={(event) =>
                            updatePayment(sale.id, index, { reference: event.target.value })
                          }
                        />
                      </label>
                    )}
                    {lines.length > 1 && (
                      <button
                        className="text-button"
                        type="button"
                        onClick={() =>
                          setPaymentLines((current) => ({
                            ...current,
                            [sale.id]: current[sale.id].filter((_, i) => i !== index),
                          }))
                        }
                      >
                        Remove
                      </button>
                    )}
                  </div>
                ))}
              </div>
              <div className="payment-actions">
                <button
                  className="text-button"
                  type="button"
                  onClick={() =>
                    setPaymentLines((current) => ({
                      ...current,
                      [sale.id]: [
                        ...current[sale.id],
                        { method: 'Cash', amount: '0.00', reference: '' },
                      ],
                    }))
                  }
                >
                  Split payment
                </button>
                <span className={enteredMinor === sale.totalMinor ? 'balanced' : 'unbalanced'}>
                  {(enteredMinor / 100).toFixed(2)} / {(sale.totalMinor / 100).toFixed(2)}
                </span>
              </div>
              <button
                className="primary-button compact"
                disabled={processingId === sale.id || enteredMinor !== sale.totalMinor}
                type="button"
                onClick={() => void completePayment(sale)}
              >
                {processingId === sale.id ? 'Completing…' : 'Complete payment'}
              </button>
            </article>
          )
        })}
      </div>
      {sales.length === 0 && !error && (
        <div className="empty-panel">
          <h3>No customers waiting</h3>
          <p>Sales sent by a pharmacist will appear here automatically.</p>
        </div>
      )}
    </section>
  )
}

function Receipt({ receipt, onClose }: { receipt: ReceiptDetails; onClose: () => void }) {
  return (
    <section className="receipt-view" aria-labelledby="receipt-title">
      <div className="receipt-actions">
        <button className="secondary-button" type="button" onClick={onClose}>
          Back to queue
        </button>
        <button className="primary-button compact" type="button" onClick={() => window.print()}>
          Print receipt
        </button>
      </div>
      <article className="receipt-paper">
        <header>
          <p className="eyebrow">MediFlow</p>
          <h2 id="receipt-title">Payment receipt</h2>
          <strong>{receipt.receiptNumber}</strong>
          <p>{new Date(receipt.completedAtUtc).toLocaleString()}</p>
        </header>
        <div className="receipt-meta">
          <span>Customer</span>
          <strong>{receipt.sale.patientName || 'Walk-in customer'}</strong>
          <span>Cashier</span>
          <strong>{receipt.cashierName}</strong>
        </div>
        <table>
          <thead>
            <tr>
              <th>Item</th>
              <th>Quantity</th>
              <th>Amount</th>
            </tr>
          </thead>
          <tbody>
            {receipt.sale.items.map((item) => (
              <tr key={item.id}>
                <td>{item.medicineName}</td>
                <td>{item.quantity}</td>
                <td>{(item.lineTotalMinor / 100).toFixed(2)}</td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <th colSpan={2}>Total</th>
              <th>
                {(receipt.sale.totalMinor / 100).toFixed(2)} {receipt.sale.currency}
              </th>
            </tr>
          </tfoot>
        </table>
        <div className="receipt-payments">
          <h3>Payments</h3>
          {receipt.payments.map((payment, index) => (
            <p key={index}>
              <span>
                {paymentMethods.find(([value]) => value === payment.method)?.[1] || payment.method}
                {payment.reference ? ` · ${payment.reference}` : ''}
              </span>
              <strong>
                {(payment.amountMinor / 100).toFixed(2)} {payment.currency}
              </strong>
            </p>
          ))}
        </div>
        <footer>Thank you for visiting. Come again.</footer>
      </article>
    </section>
  )
}
