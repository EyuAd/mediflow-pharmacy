import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import {
  catalogueApi,
  clinicalApi,
  inventoryApi,
  salesApi,
  type BatchStockSummary,
  type MedicineSummary,
  type PatientSummary,
  type PrescriptionSummary,
  type SaleSummary,
} from './api'
import { findMedicineByBarcode } from './barcode'
import { DispensingSearch } from './DispensingSearch'

type SaleLine = { medicineId: string; quantity: string }
const emptyLine = (): SaleLine => ({ medicineId: '', quantity: '1' })

export function Dispensing({ onOpenPayments }: { onOpenPayments?: () => void }) {
  const [medicines, setMedicines] = useState<MedicineSummary[]>([])
  const [batches, setBatches] = useState<BatchStockSummary[]>([])
  const [patients, setPatients] = useState<PatientSummary[]>([])
  const [prescriptions, setPrescriptions] = useState<PrescriptionSummary[]>([])
  const [drafts, setDrafts] = useState<SaleSummary[]>([])
  const [patientId, setPatientId] = useState('')
  const [prescriptionId, setPrescriptionId] = useState('')
  const [coveredMedicineIds, setCoveredMedicineIds] = useState<string[]>([])
  const [lines, setLines] = useState<SaleLine[]>([emptyLine()])
  const [barcode, setBarcode] = useState('')
  const [overrideReasons, setOverrideReasons] = useState<Record<string, string>>({})
  const [draftReasons, setDraftReasons] = useState<Record<string, string>>({})
  const [cancelReasons, setCancelReasons] = useState<Record<string, string>>({})
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [paymentReady, setPaymentReady] = useState(false)

  const load = useCallback(async () => {
    try {
      const [medicineItems, patientItems, prescriptionItems, draftItems, batchItems] =
        await Promise.all([
          catalogueApi.listMedicines(),
          clinicalApi.listPatients(),
          clinicalApi.listPrescriptions(),
          salesApi.listDrafts(),
          inventoryApi.listBatchStock(),
        ])
      setMedicines(medicineItems)
      setBatches(batchItems)
      setPatients(patientItems)
      setPrescriptions(prescriptionItems)
      setDrafts(draftItems)
    } catch (reason) {
      setError(
        reason instanceof Error ? reason.message : 'Could not load the dispensing workspace.',
      )
    }
  }, [])

  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])

  async function selectPrescription(id: string) {
    setPrescriptionId(id)
    setCoveredMedicineIds([])
    if (!id) return
    try {
      const details = await clinicalApi.getPrescription(id)
      setCoveredMedicineIds(details.items.map((item) => item.medicineId))
      if (details.prescription.patientId) setPatientId(details.prescription.patientId)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load the prescription.')
    }
  }

  const warningMedicines = useMemo(
    () =>
      lines
        .map((line) => medicines.find((item) => item.id === line.medicineId))
        .filter((item): item is MedicineSummary =>
          Boolean(item?.requiresPrescription && !coveredMedicineIds.includes(item.id)),
        ),
    [lines, medicines, coveredMedicineIds],
  )

  function updateLine(index: number, changes: Partial<SaleLine>) {
    setLines((current) =>
      current.map((line, lineIndex) => (lineIndex === index ? { ...line, ...changes } : line)),
    )
  }

  function scanMedicine(event: FormEvent) {
    event.preventDefault()
    setError('')
    setSuccess('')
    setPaymentReady(false)
    const matched = findMedicineByBarcode(medicines, barcode)
    if (!matched) {
      setError(
        `Barcode “${barcode.trim()}” is not assigned to an active product. Ask an administrator to add it in the catalogue.`,
      )
      return
    }

    addMedicine(matched)
    setBarcode('')
  }

  function addMedicine(medicine: MedicineSummary) {
    setError('')
    setPaymentReady(false)
    setLines((current) => {
      const existingIndex = current.findIndex((line) => line.medicineId === medicine.id)
      if (existingIndex >= 0) {
        return current.map((line, index) =>
          index === existingIndex
            ? { ...line, quantity: String(Number(line.quantity || 0) + 1) }
            : line,
        )
      }
      const emptyIndex = current.findIndex((line) => !line.medicineId)
      if (emptyIndex >= 0)
        return current.map((line, index) =>
          index === emptyIndex ? { medicineId: medicine.id, quantity: '1' } : line,
        )
      return [...current, { medicineId: medicine.id, quantity: '1' }]
    })
    setSuccess(`${medicine.name} added to the sale.`)
  }

  async function prepareAndSubmit(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setSuccess('')
    setPaymentReady(false)
    try {
      const draft = await salesApi.createDraft({
        patientId: patientId || null,
        prescriptionId: prescriptionId || null,
        items: lines.map((line) => ({
          medicineId: line.medicineId,
          quantity: Number(line.quantity),
        })),
      })
      const submitted = await salesApi.submit(
        draft.id,
        warningMedicines.map((medicine) => ({
          medicineId: medicine.id,
          reason: overrideReasons[medicine.id] || '',
        })),
      )
      setPatientId('')
      setPrescriptionId('')
      setCoveredMedicineIds([])
      setOverrideReasons({})
      setLines([emptyLine()])
      setSuccess(
        `${onOpenPayments ? 'Sale ready for payment' : 'Sale sent to the cashier'}. Total: ${(submitted.totalMinor / 100).toFixed(2)} ${submitted.currency}.`,
      )
      setPaymentReady(true)
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not submit the sale.')
      await load()
    } finally {
      setSaving(false)
    }
  }

  async function submitSavedDraft(draft: SaleSummary) {
    setSaving(true)
    setError('')
    setSuccess('')
    setPaymentReady(false)
    try {
      const overrides = draft.items
        .filter(
          (item) =>
            medicines.find((medicine) => medicine.id === item.medicineId)?.requiresPrescription,
        )
        .map((item) => ({
          medicineId: item.medicineId,
          reason: draftReasons[`${draft.id}:${item.medicineId}`] || '',
        }))
      const submitted = await salesApi.submit(draft.id, overrides)
      setSuccess(
        `${onOpenPayments ? 'Saved draft ready for payment' : 'Saved draft sent to the cashier'}. Total: ${(submitted.totalMinor / 100).toFixed(2)} ${submitted.currency}.`,
      )
      setPaymentReady(true)
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not submit the saved draft.')
    } finally {
      setSaving(false)
    }
  }

  async function cancelSale(sale: SaleSummary) {
    setSaving(true)
    setError('')
    setSuccess('')
    setPaymentReady(false)
    try {
      await salesApi.cancel(sale.id, cancelReasons[sale.id] || '')
      setSuccess('Unpaid sale cancelled. Reserved stock is available again.')
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not cancel the sale.')
    } finally {
      setSaving(false)
    }
  }

  return (
    <section aria-labelledby="dispensing-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Pharmacist workspace</p>
          <h2 id="dispensing-title">Prepare a sale</h2>
        </div>
        <span className="count-chip">
          {drafts.length} unpaid {drafts.length === 1 ? 'sale' : 'sales'}
        </span>
      </div>
      <p className="muted">
        {onOpenPayments
          ? 'Prepare the sale, then receive payment and print the receipt using the same account. Stock is reserved by earliest expiry.'
          : 'MediFlow reserves unexpired stock by earliest expiry when you send the sale to the cashier.'}
      </p>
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
      {paymentReady && onOpenPayments && (
        <button className="primary-button compact" type="button" onClick={onOpenPayments}>
          Continue to payment
        </button>
      )}
      <form className="scanner-panel" onSubmit={scanMedicine}>
        <div>
          <strong>Scan product barcode</strong>
          <span>
            Keep this field selected, then scan. Scanning the same product increases its quantity.
          </span>
        </div>
        <label>
          <span className="sr-only">Product barcode</span>
          <input
            autoFocus
            autoComplete="off"
            maxLength={128}
            placeholder="Scan barcode and press Enter"
            value={barcode}
            onChange={(event) => setBarcode(event.target.value)}
          />
        </label>
        <button className="secondary-button" type="submit" disabled={!barcode.trim()}>
          Add scanned product
        </button>
      </form>
      <DispensingSearch
        medicines={medicines}
        batches={batches}
        onAdd={addMedicine}
        disabled={saving}
      />
      <form className="sale-form" onSubmit={(event) => void prepareAndSubmit(event)}>
        <div className="sale-meta">
          <label>
            Patient (optional)
            <select value={patientId} onChange={(event) => setPatientId(event.target.value)}>
              <option value="">Walk-in / not recorded</option>
              {patients.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.fullName || item.phone}
                </option>
              ))}
            </select>
          </label>
          <label>
            Prescription (optional)
            <select
              value={prescriptionId}
              onChange={(event) => void selectPrescription(event.target.value)}
            >
              <option value="">No prescription selected</option>
              {prescriptions.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.prescriptionNumber ||
                    item.patientName ||
                    new Date(item.createdAtUtc).toLocaleDateString()}
                </option>
              ))}
            </select>
          </label>
          <button
            className="secondary-button"
            type="button"
            onClick={() => setLines((current) => [...current, emptyLine()])}
          >
            Add product
          </button>
        </div>
        {lines.map((line, index) => (
          <div className="sale-line" key={index}>
            <span className="line-number">{index + 1}</span>
            <label>
              Product
              <select
                required
                value={line.medicineId}
                aria-label="Product"
                onChange={(event) => updateLine(index, { medicineId: event.target.value })}
              >
                <option value="">Select a medicine or cosmetic</option>
                {medicines.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name} {item.strength}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Quantity
              <input
                min="0.001"
                required
                step="0.001"
                type="number"
                value={line.quantity}
                onChange={(event) => updateLine(index, { quantity: event.target.value })}
              />
            </label>
            {lines.length > 1 && (
              <button
                className="text-button remove-line"
                type="button"
                onClick={() => setLines((current) => current.filter((_, i) => i !== index))}
              >
                Remove
              </button>
            )}
          </div>
        ))}
        {warningMedicines.map((medicine) => (
          <label className="override-box" key={medicine.id}>
            <span>Override required for {medicine.name}</span>
            <textarea
              required
              minLength={3}
              maxLength={1000}
              placeholder="Record the professional reason for dispensing without a matching prescription"
              value={overrideReasons[medicine.id] || ''}
              onChange={(event) =>
                setOverrideReasons((current) => ({ ...current, [medicine.id]: event.target.value }))
              }
            />
          </label>
        ))}
        <button
          className="primary-button compact"
          disabled={saving || medicines.length === 0}
          type="submit"
        >
          {saving ? 'Submitting…' : onOpenPayments ? 'Prepare for payment' : 'Send to cashier'}
        </button>
      </form>
      {drafts.length > 0 && (
        <div className="saved-drafts">
          <h3>Unpaid sales</h3>
          <p className="muted">
            Drafts and sales awaiting payment appear here. Cancelling an unpaid sale releases its
            reserved stock. Refresh to see recent cashier activity.
          </p>
          <button
            className="secondary-button"
            type="button"
            disabled={saving}
            onClick={() => void load()}
          >
            Refresh unpaid sales
          </button>
          {drafts.map((draft) => (
            <article className="draft-card" key={draft.id}>
              <div>
                <strong>{draft.patientName || 'Walk-in customer'}</strong>
                <span className="pill">
                  {draft.status === 'Submitted' ? 'Awaiting payment' : 'Draft'}
                </span>
                <small>{new Date(draft.createdAtUtc).toLocaleString()}</small>
              </div>
              <ul>
                {draft.items.map((item) => (
                  <li key={item.id}>
                    <span>
                      {item.medicineName} × {item.quantity}
                    </span>
                    {draft.status === 'Draft' &&
                      medicines.find((medicine) => medicine.id === item.medicineId)
                        ?.requiresPrescription && (
                        <input
                          aria-label={`Override reason for ${item.medicineName}`}
                          placeholder="Override reason, if needed"
                          value={draftReasons[`${draft.id}:${item.medicineId}`] || ''}
                          onChange={(event) =>
                            setDraftReasons((current) => ({
                              ...current,
                              [`${draft.id}:${item.medicineId}`]: event.target.value,
                            }))
                          }
                        />
                      )}
                  </li>
                ))}
              </ul>
              {draft.status === 'Draft' && (
                <button
                  className="secondary-button"
                  disabled={saving}
                  type="button"
                  onClick={() => void submitSavedDraft(draft)}
                >
                  Send saved draft
                </button>
              )}
              <label>
                Cancellation reason
                <input
                  maxLength={500}
                  value={cancelReasons[draft.id] || ''}
                  onChange={(event) =>
                    setCancelReasons((current) => ({ ...current, [draft.id]: event.target.value }))
                  }
                />
              </label>
              <button
                className="secondary-button"
                type="button"
                disabled={saving || (cancelReasons[draft.id] || '').trim().length < 5}
                onClick={() => void cancelSale(draft)}
              >
                Cancel unpaid sale
              </button>
            </article>
          ))}
        </div>
      )}
    </section>
  )
}
