import { useCallback, useEffect, useState, type FormEvent } from 'react'
import {
  catalogueApi,
  clinicalApi,
  type MedicineSummary,
  type PatientSummary,
  type PrescriptionSummary,
} from './api'

type PrescriptionLine = {
  medicineId: string
  dosage: string
  frequency: string
  duration: string
  instructions: string
}
const emptyLine = (): PrescriptionLine => ({
  medicineId: '',
  dosage: '',
  frequency: '',
  duration: '',
  instructions: '',
})

export function ClinicalRecords() {
  const [patients, setPatients] = useState<PatientSummary[]>([])
  const [prescriptions, setPrescriptions] = useState<PrescriptionSummary[]>([])
  const [medicines, setMedicines] = useState<MedicineSummary[]>([])
  const [patientName, setPatientName] = useState('')
  const [patientPhone, setPatientPhone] = useState('')
  const [patientSex, setPatientSex] = useState('')
  const [patientBirthDate, setPatientBirthDate] = useState('')
  const [patientAge, setPatientAge] = useState('')
  const [selectedPatientId, setSelectedPatientId] = useState('')
  const [prescriptionNumber, setPrescriptionNumber] = useState('')
  const [prescriptionDate, setPrescriptionDate] = useState('')
  const [prescriberName, setPrescriberName] = useState('')
  const [institution, setInstitution] = useState('')
  const [notes, setNotes] = useState('')
  const [lines, setLines] = useState<PrescriptionLine[]>([emptyLine()])
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  const load = useCallback(async () => {
    try {
      const [patientItems, prescriptionItems, medicineItems] = await Promise.all([
        clinicalApi.listPatients(),
        clinicalApi.listPrescriptions(),
        catalogueApi.listMedicines(),
      ])
      setPatients(patientItems)
      setPrescriptions(prescriptionItems)
      setMedicines(medicineItems)
      setLines((current) =>
        current.map((line) =>
          line.medicineId ? line : { ...line, medicineId: medicineItems[0]?.id || '' },
        ),
      )
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not load clinical records.')
    }
  }, [])

  useEffect(() => {
    const timer = window.setTimeout(() => void load(), 0)
    return () => window.clearTimeout(timer)
  }, [load])

  async function createPatient(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setSuccess('')
    try {
      const created = await clinicalApi.createPatient({
        fullName: patientName || null,
        phone: patientPhone || null,
        sex: patientSex || null,
        dateOfBirth: patientBirthDate || null,
        statedAgeYears: patientAge ? Number(patientAge) : null,
      })
      setPatients((current) => [created, ...current])
      setSelectedPatientId(created.id)
      setPatientName('')
      setPatientPhone('')
      setPatientSex('')
      setPatientBirthDate('')
      setPatientAge('')
      setSuccess('Patient saved and selected for the prescription.')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not save the patient.')
    } finally {
      setSaving(false)
    }
  }

  function updateLine(index: number, changes: Partial<PrescriptionLine>) {
    setLines((current) =>
      current.map((line, lineIndex) => (lineIndex === index ? { ...line, ...changes } : line)),
    )
  }

  async function createPrescription(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setSuccess('')
    try {
      await clinicalApi.createPrescription({
        patientId: selectedPatientId || null,
        prescriptionNumber: prescriptionNumber || null,
        prescriptionDate: prescriptionDate || null,
        prescriberName: prescriberName || null,
        institution: institution || null,
        notes: notes || null,
        items: lines.map((line) => ({
          medicineId: line.medicineId,
          dosage: line.dosage || null,
          frequency: line.frequency || null,
          duration: line.duration || null,
          instructions: line.instructions || null,
        })),
      })
      setSelectedPatientId('')
      setPrescriptionNumber('')
      setPrescriptionDate('')
      setPrescriberName('')
      setInstitution('')
      setNotes('')
      setLines([{ ...emptyLine(), medicineId: medicines[0]?.id || '' }])
      setSuccess('Prescription recorded securely.')
      await load()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not save the prescription.')
    } finally {
      setSaving(false)
    }
  }

  return (
    <section aria-labelledby="clinical-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Dispensing records</p>
          <h2 id="clinical-title">Patients & prescriptions</h2>
        </div>
        <span className="privacy-chip">Sensitive information</span>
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
      <form className="patient-form" onSubmit={(event) => void createPatient(event)}>
        <div className="form-title">
          <h3>Add a patient (optional)</h3>
          <p className="muted">
            Enter a name or phone number to save a patient. Other details are optional.
          </p>
        </div>
        <label>
          Full name
          <input value={patientName} onChange={(event) => setPatientName(event.target.value)} />
        </label>
        <label>
          Phone
          <input value={patientPhone} onChange={(event) => setPatientPhone(event.target.value)} />
        </label>
        <label>
          Sex
          <select value={patientSex} onChange={(event) => setPatientSex(event.target.value)}>
            <option value="">Not recorded</option>
            <option>Female</option>
            <option>Male</option>
            <option>Other</option>
            <option>Unknown</option>
          </select>
        </label>
        <label>
          Date of birth
          <input
            disabled={Boolean(patientAge)}
            type="date"
            value={patientBirthDate}
            onChange={(event) => setPatientBirthDate(event.target.value)}
          />
        </label>
        <label>
          Stated age (years)
          <input
            disabled={Boolean(patientBirthDate)}
            min="0"
            max="150"
            type="number"
            value={patientAge}
            onChange={(event) => setPatientAge(event.target.value)}
          />
        </label>
        <button
          className="primary-button compact"
          disabled={saving || (!patientName.trim() && !patientPhone.trim())}
          type="submit"
        >
          Save patient
        </button>
      </form>
      <form className="prescription-form" onSubmit={(event) => void createPrescription(event)}>
        <div className="purchase-header">
          <div>
            <h3>Record a prescription</h3>
            <p className="muted">
              Patient, prescriber, and prescription reference details are optional.
            </p>
          </div>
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
        <div className="clinical-meta">
          <label>
            Patient (optional)
            <select
              value={selectedPatientId}
              onChange={(event) => setSelectedPatientId(event.target.value)}
            >
              <option value="">No patient selected</option>
              {patients.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.fullName || item.phone}
                </option>
              ))}
            </select>
          </label>
          <label>
            Prescription number
            <input
              value={prescriptionNumber}
              onChange={(event) => setPrescriptionNumber(event.target.value)}
            />
          </label>
          <label>
            Prescription date
            <input
              type="date"
              value={prescriptionDate}
              onChange={(event) => setPrescriptionDate(event.target.value)}
            />
          </label>
          <label>
            Prescriber
            <input
              value={prescriberName}
              onChange={(event) => setPrescriberName(event.target.value)}
            />
          </label>
          <label>
            Institution
            <input value={institution} onChange={(event) => setInstitution(event.target.value)} />
          </label>
        </div>
        {lines.map((line, index) => (
          <div className="prescription-line" key={index}>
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
              Dosage
              <input
                placeholder="e.g., 1 tablet"
                value={line.dosage}
                onChange={(event) => updateLine(index, { dosage: event.target.value })}
              />
            </label>
            <label>
              Frequency
              <input
                placeholder="e.g., twice daily"
                value={line.frequency}
                onChange={(event) => updateLine(index, { frequency: event.target.value })}
              />
            </label>
            <label>
              Duration
              <input
                placeholder="e.g., 7 days"
                value={line.duration}
                onChange={(event) => updateLine(index, { duration: event.target.value })}
              />
            </label>
            <label>
              Instructions
              <input
                value={line.instructions}
                onChange={(event) => updateLine(index, { instructions: event.target.value })}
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
        <label>
          Private notes
          <textarea
            maxLength={2000}
            value={notes}
            onChange={(event) => setNotes(event.target.value)}
          />
        </label>
        <button
          className="primary-button compact receive-button"
          disabled={saving || medicines.length === 0}
          type="submit"
        >
          Save prescription
        </button>
      </form>
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Recorded</th>
              <th>Patient</th>
              <th>Prescription</th>
              <th>Prescriber</th>
              <th>Institution</th>
              <th>Items</th>
            </tr>
          </thead>
          <tbody>
            {prescriptions.map((item) => (
              <tr key={item.id}>
                <td>{new Date(item.createdAtUtc).toLocaleString()}</td>
                <td>{item.patientName ?? 'Not recorded'}</td>
                <td>{item.prescriptionNumber ?? '—'}</td>
                <td>{item.prescriberName ?? '—'}</td>
                <td>{item.institution ?? '—'}</td>
                <td>{item.itemCount}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {prescriptions.length === 0 && (
          <p className="table-message">No prescriptions have been recorded yet.</p>
        )}
      </div>
    </section>
  )
}
