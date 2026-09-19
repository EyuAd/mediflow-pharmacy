import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import {
  catalogueApi,
  clinicalApi,
  salesApi,
  type MedicineSummary,
  type PatientSummary,
  type PrescriptionSummary,
  type SaleSummary,
} from './api'

type SaleLine = { medicineId: string; quantity: string }
const emptyLine = (): SaleLine => ({ medicineId: '', quantity: '1' })

export function Dispensing() {
  const [medicines, setMedicines] = useState<MedicineSummary[]>([])
  const [patients, setPatients] = useState<PatientSummary[]>([])
  const [prescriptions, setPrescriptions] = useState<PrescriptionSummary[]>([])
  const [drafts, setDrafts] = useState<SaleSummary[]>([])
  const [patientId, setPatientId] = useState('')
  const [prescriptionId, setPrescriptionId] = useState('')
  const [coveredMedicineIds, setCoveredMedicineIds] = useState<string[]>([])
  const [lines, setLines] = useState<SaleLine[]>([emptyLine()])
  const [overrideReasons, setOverrideReasons] = useState<Record<string, string>>({})
  const [draftReasons, setDraftReasons] = useState<Record<string, string>>({})
  const [cancelReasons, setCancelReasons] = useState<Record<string, string>>({})
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  const load = useCallback(async () => {
    try {
      const [medicineItems, patientItems, prescriptionItems, draftItems] = await Promise.all([
        catalogueApi.listMedicines(),
        clinicalApi.listPatients(),
        clinicalApi.listPrescriptions(),
        salesApi.listDrafts(),
      ])
      setMedicines(medicineItems)
      setPatients(patientItems)
      setPrescriptions(prescriptionItems)
      setDrafts(draftItems)
      setLines((current) =>
        current.map((line) =>
          line.medicineId ? line : { ...line, medicineId: medicineItems[0]?.id || '' },
        ),
      )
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

  async function prepareAndSubmit(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setSuccess('')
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
      setLines([{ ...emptyLine(), medicineId: medicines[0]?.id || '' }])
      setSuccess(
        `Sale sent to the cashier. Total: ${(submitted.totalMinor / 100).toFixed(2)} ${submitted.currency}.`,
      )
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
        `Saved draft sent to the cashier. Total: ${(submitted.totalMinor / 100).toFixed(2)} ${submitted.currency}.`,
      )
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
        MediFlow reserves unexpired stock by earliest expiry when you send the sale to the cashier.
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
            onClick={() =>
              setLines((current) => [
                ...current,
                { ...emptyLine(), medicineId: medicines[0]?.id || '' },
              ])
            }
          >
            Add medicine
          </button>
        </div>
        {lines.map((line, index) => (
          <div className="sale-line" key={index}>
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
          {saving ? 'Submitting…' : 'Send to cashier'}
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
