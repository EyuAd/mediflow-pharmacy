import { useCallback, useEffect, useState, type FormEvent } from 'react'
import {
  catalogueApi,
  inventoryApi,
  type MedicineSummary,
  type PurchaseSummary,
  type SupplierSummary,
} from './api'
import { findMedicineByBarcode } from './barcode'
import { ExcelInvoiceImport } from './ExcelInvoiceImport'
import { moneyMinor, type PurchaseLine } from './invoiceImport'

const emptyLine = (): PurchaseLine => ({
  medicineId: '',
  batchNumber: '',
  expiryDate: '',
  quantity: '1',
  unitCost: '',
  sellingPrice: '',
})
const money = new Intl.NumberFormat('en-ET', { style: 'currency', currency: 'ETB' })

export function Purchasing() {
  const [suppliers, setSuppliers] = useState<SupplierSummary[]>([])
  const [medicines, setMedicines] = useState<MedicineSummary[]>([])
  const [purchases, setPurchases] = useState<PurchaseSummary[]>([])
  const [supplierName, setSupplierName] = useState('')
  const [supplierPhone, setSupplierPhone] = useState('')
  const [supplierId, setSupplierId] = useState('')
  const [invoiceNumber, setInvoiceNumber] = useState('')
  const [lines, setLines] = useState<PurchaseLine[]>([emptyLine()])
  const [barcode, setBarcode] = useState('')
  const [hasImportedRows, setHasImportedRows] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  const load = useCallback(async () => {
    try {
      const [supplierItems, medicineItems, purchaseItems] = await Promise.all([
        inventoryApi.listSuppliers(),
        catalogueApi.listMedicines(),
        inventoryApi.listPurchases(),
      ])
      setSuppliers(supplierItems)
      setMedicines(medicineItems)
      setPurchases(purchaseItems)
      setSupplierId((current) => current || supplierItems[0]?.id || '')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load purchasing data.')
    }
  }, [])

  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])

  async function createSupplier(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setSuccess('')
    try {
      const created = await inventoryApi.createSupplier({
        name: supplierName,
        phone: supplierPhone || null,
        address: null,
      })
      setSuppliers((current) => [...current, created].sort((a, b) => a.name.localeCompare(b.name)))
      setSupplierId(created.id)
      setSupplierName('')
      setSupplierPhone('')
      setSuccess('Supplier added.')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not add the supplier.')
    } finally {
      setSaving(false)
    }
  }

  function updateLine(index: number, changes: Partial<PurchaseLine>) {
    setLines((current) =>
      current.map((line, lineIndex) => (lineIndex === index ? { ...line, ...changes } : line)),
    )
  }

  function scanPurchaseMedicine(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSuccess('')
    const matched = findMedicineByBarcode(medicines, barcode)
    if (!matched) {
      setError(
        `Barcode “${barcode.trim()}” is not assigned to an active medicine. Add it in the catalogue before receiving stock.`,
      )
      return
    }
    setLines((current) => {
      const emptyIndex = current.findIndex(
        (line) => !line.medicineId && !line.batchNumber && !line.expiryDate,
      )
      if (emptyIndex >= 0)
        return current.map((line, index) =>
          index === emptyIndex ? { ...line, medicineId: matched.id } : line,
        )
      return [...current, { ...emptyLine(), medicineId: matched.id }]
    })
    setBarcode('')
    setSuccess(`${matched.name} added. Enter its batch, expiry date, quantity, and prices.`)
  }

  async function receivePurchase(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setSuccess('')
    try {
      if (hasImportedRows && !invoiceNumber.trim())
        throw new Error('Enter the supplier invoice reference before receiving imported rows.')
      const items = lines.map((line) => {
        const unitCostMinor = moneyMinor(line.unitCost)
        const sellingPriceMinor = moneyMinor(line.sellingPrice)
        if (unitCostMinor === null || sellingPriceMinor === null)
          throw new Error('Enter valid prices with at most two decimal places.')
        return {
          medicineId: line.medicineId,
          batchNumber: line.batchNumber,
          expiryDate: line.expiryDate,
          quantity: Number(line.quantity),
          unitCostMinor,
          sellingPriceMinor,
        }
      })
      await inventoryApi.receivePurchase({
        supplierId,
        invoiceNumber: invoiceNumber || null,
        items,
      })
      setInvoiceNumber('')
      setLines([emptyLine()])
      setHasImportedRows(false)
      setSuccess('Purchase received and stock updated.')
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not receive the purchase.')
    } finally {
      setSaving(false)
    }
  }

  return (
    <section aria-labelledby="purchasing-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Stock receiving</p>
          <h2 id="purchasing-title">Purchases</h2>
        </div>
        <span className="count-chip">
          {purchases.length} {purchases.length === 1 ? 'purchase' : 'purchases'}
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
      <form
        className="compact-card purchasing-card"
        onSubmit={(event) => void createSupplier(event)}
      >
        <div>
          <h3>Add supplier</h3>
          <p className="muted">Select a supplier for every purchase.</p>
        </div>
        <label>
          Name
          <input
            required
            minLength={2}
            value={supplierName}
            onChange={(event) => setSupplierName(event.target.value)}
          />
        </label>
        <label>
          Phone (optional)
          <input value={supplierPhone} onChange={(event) => setSupplierPhone(event.target.value)} />
        </label>
        <button className="primary-button compact" disabled={saving} type="submit">
          Add supplier
        </button>
      </form>
      <form className="scanner-panel" onSubmit={scanPurchaseMedicine}>
        <div>
          <strong>Scan received medicine</strong>
          <span>
            The barcode identifies the medicine. Batch number and expiry date are still entered
            below.
          </span>
        </div>
        <label>
          <span className="sr-only">Received medicine barcode</span>
          <input
            autoComplete="off"
            maxLength={128}
            placeholder="Scan barcode and press Enter"
            value={barcode}
            onChange={(event) => setBarcode(event.target.value)}
          />
        </label>
        <button className="secondary-button" type="submit" disabled={!barcode.trim()}>
          Add scanned medicine
        </button>
      </form>
      <ExcelInvoiceImport
        medicines={medicines}
        disabled={saving}
        onApply={(imported) => {
          const existing = lines.filter(
            (line) =>
              line.medicineId ||
              line.batchNumber ||
              line.expiryDate ||
              line.unitCost ||
              line.sellingPrice ||
              line.quantity !== '1',
          )
          if (existing.length + imported.length > 100)
            throw new Error(
              'A purchase supports at most 100 items including existing manual lines.',
            )
          const keys = new Set(
            lines
              .filter((line) => line.medicineId && line.batchNumber.trim())
              .map((line) => `${line.medicineId}|${line.batchNumber.trim().toLowerCase()}`),
          )
          for (const line of imported) {
            const key = `${line.medicineId}|${line.batchNumber.trim().toLowerCase()}`
            if (keys.has(key))
              throw new Error(
                'The same medicine and batch already appears in this purchase. Remove duplicate rows or combine their quantities before adding them.',
              )
            keys.add(key)
          }
          setLines((current) => [
            ...current.filter(
              (line) =>
                line.medicineId ||
                line.batchNumber ||
                line.expiryDate ||
                line.unitCost ||
                line.sellingPrice ||
                line.quantity !== '1',
            ),
            ...imported,
          ])
          setHasImportedRows(true)
          setSuccess(
            `${imported.length} reviewed ${imported.length === 1 ? 'row' : 'rows'} added to the purchase. Verify the supplier and invoice reference, then receive stock.`,
          )
        }}
      />
      <form className="purchase-form" onSubmit={(event) => void receivePurchase(event)}>
        <div className="purchase-header">
          <div>
            <h3>Receive a purchase</h3>
            <p className="muted">
              Enter the batch details, quantity, and prices for each medicine received.
            </p>
          </div>
          <button
            className="secondary-button"
            type="button"
            onClick={() => setLines((current) => [...current, emptyLine()])}
          >
            Add line
          </button>
        </div>
        <div className="purchase-meta">
          <label>
            Supplier
            <select
              required
              value={supplierId}
              onChange={(event) => setSupplierId(event.target.value)}
            >
              <option value="">Select a supplier</option>
              {suppliers.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name}
                </option>
              ))}
            </select>
          </label>
          <label>
            {hasImportedRows
              ? 'Invoice reference (required for Excel imports)'
              : 'Invoice number (optional)'}
            <input
              required={hasImportedRows}
              value={invoiceNumber}
              onChange={(event) => setInvoiceNumber(event.target.value)}
            />
          </label>
        </div>
        {lines.map((line, index) => (
          <div className="purchase-line" key={index}>
            <span className="line-number">{index + 1}</span>
            <label>
              Medicine
              <select
                required
                value={line.medicineId}
                onChange={(event) => updateLine(index, { medicineId: event.target.value })}
              >
                <option value="">Select a medicine</option>
                {medicines.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name} {item.strength}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Batch number
              <input
                required
                value={line.batchNumber}
                onChange={(event) => updateLine(index, { batchNumber: event.target.value })}
              />
            </label>
            <label>
              Expiry date
              <input
                required
                type="date"
                value={line.expiryDate}
                onChange={(event) => updateLine(index, { expiryDate: event.target.value })}
              />
            </label>
            <label>
              Quantity
              <input
                required
                min="0.001"
                step="0.001"
                type="number"
                value={line.quantity}
                onChange={(event) => updateLine(index, { quantity: event.target.value })}
              />
            </label>
            <label>
              Unit cost (ETB)
              <input
                required
                min="0"
                step="0.01"
                type="number"
                value={line.unitCost}
                onChange={(event) => updateLine(index, { unitCost: event.target.value })}
              />
            </label>
            <label>
              Selling price (ETB)
              <input
                required
                min="0"
                step="0.01"
                type="number"
                value={line.sellingPrice}
                onChange={(event) => updateLine(index, { sellingPrice: event.target.value })}
              />
            </label>
            {lines.length > 1 && (
              <button
                className="text-button remove-line"
                type="button"
                onClick={() =>
                  setLines((current) => current.filter((_, lineIndex) => lineIndex !== index))
                }
              >
                Remove
              </button>
            )}
          </div>
        ))}
        <button
          className="primary-button compact receive-button"
          disabled={saving || !supplierId || medicines.length === 0}
          type="submit"
        >
          Receive stock
        </button>
      </form>
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Received</th>
              <th>Supplier</th>
              <th>Invoice</th>
              <th>Items</th>
              <th>Total cost</th>
            </tr>
          </thead>
          <tbody>
            {purchases.map((item) => (
              <tr key={item.id}>
                <td>{new Date(item.receivedAtUtc).toLocaleString()}</td>
                <td>{item.supplierName}</td>
                <td>{item.invoiceNumber ?? '—'}</td>
                <td>{item.itemCount}</td>
                <td>{money.format(item.totalCostMinor / 100)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {purchases.length === 0 && (
          <p className="table-message">No purchases have been received yet.</p>
        )}
      </div>
    </section>
  )
}
