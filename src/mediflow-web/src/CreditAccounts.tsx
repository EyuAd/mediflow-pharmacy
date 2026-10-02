import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { creditApi, type CreditAccount, type RepaymentSummary } from './api'
import { downloadCsv } from './csv'
import { paymentReference } from './paymentReference'

const money = (minor: number) => (minor / 100).toFixed(2)
const methods = [
  ['Cash', 'Cash'],
  ['Card', 'Card'],
  ['BankTransfer', 'Bank transfer'],
  ['MobilePayment', 'Mobile payment'],
]

export function CreditAccounts() {
  const [accounts, setAccounts] = useState<CreditAccount[]>([])
  const [history, setHistory] = useState<RepaymentSummary[]>([])
  const [selected, setSelected] = useState('')
  const [amount, setAmount] = useState('')
  const [method, setMethod] = useState('Cash')
  const [reference, setReference] = useState('')
  const [search, setSearch] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [receipt, setReceipt] = useState<RepaymentSummary | null>(null)
  const attempt = useRef<{ signature: string; key: string } | null>(null)
  const load = useCallback(async () => {
    try {
      const [items, payments] = await Promise.all([creditApi.list(), creditApi.history()])
      setAccounts(items)
      setHistory(payments)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load credit accounts.')
    } finally {
      setLoading(false)
    }
  }, [])
  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])
  const account = accounts.find((a) => a.saleId === selected)
  const visible = accounts.filter((a) =>
    `${a.customerName} ${a.receiptNumber}`.toLowerCase().includes(search.toLowerCase()),
  )

  async function receive(event: FormEvent) {
    event.preventDefault()
    if (!account) return
    setBusy(true)
    setError('')
    try {
      if (!/^\d+(\.\d{1,2})?$/.test(amount))
        throw new Error('Enter an amount with at most two decimal places.')
      const [whole, fraction = ''] = amount.split('.')
      const amountMinor = Number(whole) * 100 + Number(fraction.padEnd(2, '0'))
      if (
        !Number.isSafeInteger(amountMinor) ||
        amountMinor <= 0 ||
        amountMinor > account.outstandingMinor
      )
        throw new Error('Enter an amount within the outstanding balance.')
      const input = { amountMinor, method, reference: reference.trim() || null }
      const signature = JSON.stringify([selected, input])
      const pendingKey = `mediflow.pending-repayment.${selected}`
      if (attempt.current?.signature !== signature) {
        const saved = sessionStorage.getItem(pendingKey)
        if (saved) {
          const pending: unknown = JSON.parse(saved)
          if (
            pending &&
            typeof pending === 'object' &&
            'signature' in pending &&
            pending.signature === signature &&
            'key' in pending &&
            typeof pending.key === 'string'
          )
            attempt.current = { signature, key: pending.key }
        }
      }
      if (attempt.current?.signature !== signature)
        attempt.current = { signature, key: paymentReference() }
      sessionStorage.setItem(pendingKey, JSON.stringify(attempt.current))
      const result = await creditApi.receive(selected, {
        ...input,
        idempotencyKey: attempt.current.key,
      })
      setReceipt(result)
      sessionStorage.removeItem(pendingKey)
      attempt.current = null
      setSelected('')
      setAmount('')
      setReference('')
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not record repayment.')
    } finally {
      setBusy(false)
    }
  }

  if (receipt)
    return (
      <section className="receipt-view">
        <div className="receipt-actions">
          <button className="secondary-button" onClick={() => setReceipt(null)}>
            Back to credit accounts
          </button>
          <button className="primary-button compact" onClick={() => window.print()}>
            Print repayment receipt
          </button>
        </div>
        <article className="receipt-paper">
          <header>
            <h2>Credit repayment receipt</h2>
            <p>MediFlow</p>
            <strong>{receipt.id}</strong>
            <p>{new Date(receipt.receivedAtUtc).toLocaleString()}</p>
          </header>
          <p>Customer: {receipt.customerName}</p>
          <p>Original sale: {receipt.saleReceiptNumber}</p>
          <p>
            Received:{' '}
            <strong>
              {money(receipt.amountMinor)} {receipt.currency}
            </strong>
          </p>
          <p>Method: {methods.find(([value]) => value === receipt.method)?.[1]}</p>
          {receipt.reference && <p>Reference: {receipt.reference}</p>}
          <p>Cashier: {receipt.cashierName}</p>
          <footer>Thank you for visiting. Come again.</footer>
        </article>
      </section>
    )

  return (
    <section aria-labelledby="credit-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Payment desk</p>
          <h2 id="credit-title">Customer credit</h2>
        </div>
        <button className="secondary-button" disabled={busy} onClick={() => void load()}>
          Refresh
        </button>
      </div>
      <p className="muted">
        Record partial or full repayments against the original receipt. Repayments reduce debt and
        increase collections; they do not create new sales revenue.
      </p>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {loading ? (
        <p>Loading credit accounts…</p>
      ) : (
        <>
          <label>
            Search customer or receipt
            <input value={search} onChange={(e) => setSearch(e.target.value)} />
          </label>
          <button
            className="secondary-button"
            onClick={() =>
              downloadCsv(
                'credit-balances.csv',
                [
                  'Receipt',
                  'Customer',
                  'Credit (ETB)',
                  'Repaid (ETB)',
                  'Credit refunded (ETB)',
                  'Outstanding (ETB)',
                ],
                visible.map((a) => [
                  a.receiptNumber,
                  a.customerName,
                  money(a.creditMinor),
                  money(a.repaidMinor),
                  money(a.creditRefundedMinor),
                  money(a.outstandingMinor),
                ]),
              )
            }
          >
            Export balances CSV
          </button>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Receipt</th>
                  <th>Customer</th>
                  <th>Original credit</th>
                  <th>Outstanding</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {visible.map((a) => (
                  <tr key={a.saleId}>
                    <td>{a.receiptNumber}</td>
                    <td>{a.customerName}</td>
                    <td>
                      {money(a.creditMinor)} {a.currency}
                    </td>
                    <td>
                      {money(a.outstandingMinor)} {a.currency}
                    </td>
                    <td>
                      {a.outstandingMinor > 0 ? (
                        <button
                          className="text-button"
                          disabled={busy}
                          onClick={() => {
                            setSelected(a.saleId)
                            setAmount(money(a.outstandingMinor))
                            setReference('')
                          }}
                        >
                          Receive repayment
                        </button>
                      ) : (
                        'Settled'
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {visible.length === 0 && <p className="table-message">No matching credit accounts.</p>}
          </div>
          {account && (
            <form className="backup-card" onSubmit={receive}>
              <h3>
                Repayment for {account.receiptNumber} · {account.customerName}
              </h3>
              <label>
                Amount (ETB)
                <input
                  type="number"
                  min="0.01"
                  max={money(account.outstandingMinor)}
                  step="0.01"
                  required
                  value={amount}
                  onChange={(e) => setAmount(e.target.value)}
                  disabled={busy}
                />
              </label>
              <label>
                Payment method
                <select value={method} onChange={(e) => setMethod(e.target.value)} disabled={busy}>
                  {methods.map(([value, label]) => (
                    <option key={value} value={value}>
                      {label}
                    </option>
                  ))}
                </select>
              </label>
              <label>
                Reference {method === 'Cash' ? '(optional)' : '(required)'}
                <input
                  required={method !== 'Cash'}
                  maxLength={120}
                  value={reference}
                  onChange={(e) => setReference(e.target.value)}
                  disabled={busy}
                />
              </label>
              <button className="primary-button compact" disabled={busy}>
                {busy ? 'Recording…' : 'Confirm repayment'}
              </button>
            </form>
          )}
          <h3>Repayment history</h3>
          <button
            className="secondary-button"
            onClick={() =>
              downloadCsv(
                'credit-repayments.csv',
                [
                  'Repayment ID',
                  'Date (UTC)',
                  'Sale receipt',
                  'Customer',
                  'Amount (ETB)',
                  'Method',
                  'Reference',
                  'Cashier',
                ],
                history.map((p) => [
                  p.id,
                  p.receivedAtUtc,
                  p.saleReceiptNumber,
                  p.customerName,
                  money(p.amountMinor),
                  p.method,
                  p.reference,
                  p.cashierName,
                ]),
              )
            }
          >
            Export repayments CSV
          </button>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Date</th>
                  <th>Sale receipt</th>
                  <th>Customer</th>
                  <th>Amount</th>
                  <th>Method</th>
                  <th>Receipt</th>
                </tr>
              </thead>
              <tbody>
                {history.map((p) => (
                  <tr key={p.id}>
                    <td>{new Date(p.receivedAtUtc).toLocaleString()}</td>
                    <td>{p.saleReceiptNumber}</td>
                    <td>{p.customerName}</td>
                    <td>
                      {money(p.amountMinor)} {p.currency}
                    </td>
                    <td>{methods.find(([value]) => value === p.method)?.[1]}</td>
                    <td>
                      <button className="text-button" onClick={() => setReceipt(p)}>
                        View receipt
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {history.length === 0 && <p className="table-message">No repayments recorded yet.</p>}
          </div>
        </>
      )}
    </section>
  )
}
