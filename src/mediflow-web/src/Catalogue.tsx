import { useCallback, useEffect, useState, type FormEvent } from 'react'
import {
  catalogueApi,
  type CategorySummary,
  type MedicineSummary,
  type SaveMedicineInput,
} from './api'

const emptyMedicine: SaveMedicineInput = {
  categoryId: '',
  name: '',
  genericName: '',
  strength: '',
  dosageForm: '',
  sellingUnit: '',
  requiresPrescription: false,
  reorderLevel: 0,
}

export function Catalogue({ canManage }: { canManage: boolean }) {
  const [categories, setCategories] = useState<CategorySummary[]>([])
  const [medicines, setMedicines] = useState<MedicineSummary[]>([])
  const [search, setSearch] = useState('')
  const [categoryName, setCategoryName] = useState('')
  const [medicine, setMedicine] = useState<SaveMedicineInput>(emptyMedicine)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')

  const load = useCallback(
    async (term: string) => {
      setLoading(true)
      setError('')
      try {
        const [categoryItems, medicineItems] = await Promise.all([
          catalogueApi.listCategories(canManage),
          catalogueApi.listMedicines(term, canManage),
        ])
        setCategories(categoryItems)
        setMedicines(medicineItems)
        setMedicine((current) =>
          current.categoryId
            ? current
            : {
                ...current,
                categoryId: categoryItems.find((item) => item.isActive)?.id ?? '',
              },
        )
      } catch (reason) {
        setError(reason instanceof Error ? reason.message : 'Could not load the catalogue.')
      } finally {
        setLoading(false)
      }
    },
    [canManage],
  )

  useEffect(() => {
    const timer = window.setTimeout(() => void load(''), 0)
    return () => window.clearTimeout(timer)
  }, [load])

  async function submitSearch(event: FormEvent) {
    event.preventDefault()
    await load(search)
  }

  async function createCategory(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    try {
      const created = await catalogueApi.createCategory({ name: categoryName, description: null })
      setCategories((current) =>
        [...current, created].sort((left, right) => left.name.localeCompare(right.name)),
      )
      setMedicine((current) => ({ ...current, categoryId: current.categoryId || created.id }))
      setCategoryName('')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not create the category.')
    } finally {
      setSaving(false)
    }
  }

  async function createMedicine(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    try {
      await catalogueApi.createMedicine(medicine)
      setMedicine({ ...emptyMedicine, categoryId: medicine.categoryId })
      setSearch('')
      await load('')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not create the medicine.')
    } finally {
      setSaving(false)
    }
  }

  async function toggleMedicine(item: MedicineSummary) {
    setError('')
    try {
      await catalogueApi.setMedicineActive(item.id, !item.isActive)
      setMedicines((current) =>
        current.map((entry) =>
          entry.id === item.id ? { ...entry, isActive: !entry.isActive } : entry,
        ),
      )
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not update the medicine.')
    }
  }

  return (
    <section aria-labelledby="catalogue-title">
      <div className="section-heading">
        <div>
          <p className="eyebrow">Inventory setup</p>
          <h2 id="catalogue-title">Medicine catalogue</h2>
        </div>
        <span className="count-chip">
          {medicines.length} {medicines.length === 1 ? 'medicine' : 'medicines'}
        </span>
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {canManage && (
        <div className="catalogue-forms">
          <form className="compact-card" onSubmit={(event) => void createCategory(event)}>
            <div>
              <h3>Add category</h3>
              <p className="muted">Group medicines for faster lookup.</p>
            </div>
            <label>
              Category name
              <input
                required
                minLength={2}
                maxLength={100}
                value={categoryName}
                onChange={(event) => setCategoryName(event.target.value)}
              />
            </label>
            <button className="primary-button compact" disabled={saving} type="submit">
              Add category
            </button>
          </form>
          <form className="medicine-form" onSubmit={(event) => void createMedicine(event)}>
            <div className="form-title">
              <h3>Add medicine</h3>
              <p className="muted">
                Add medicine details here. Record batches and prices when receiving purchases.
              </p>
            </div>
            <label>
              Category
              <select
                required
                value={medicine.categoryId}
                onChange={(event) => setMedicine({ ...medicine, categoryId: event.target.value })}
              >
                <option value="">Select a category</option>
                {categories
                  .filter((item) => item.isActive)
                  .map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.name}
                    </option>
                  ))}
              </select>
            </label>
            <label>
              Brand or medicine name
              <input
                required
                minLength={2}
                value={medicine.name}
                onChange={(event) => setMedicine({ ...medicine, name: event.target.value })}
              />
            </label>
            <label>
              Generic name
              <input
                value={medicine.genericName ?? ''}
                onChange={(event) => setMedicine({ ...medicine, genericName: event.target.value })}
              />
            </label>
            <label>
              Strength
              <input
                placeholder="e.g., 500 mg"
                value={medicine.strength ?? ''}
                onChange={(event) => setMedicine({ ...medicine, strength: event.target.value })}
              />
            </label>
            <label>
              Dosage form
              <input
                required
                placeholder="e.g., tablet"
                value={medicine.dosageForm}
                onChange={(event) => setMedicine({ ...medicine, dosageForm: event.target.value })}
              />
            </label>
            <label>
              Selling unit
              <input
                required
                placeholder="e.g., tablet"
                value={medicine.sellingUnit}
                onChange={(event) => setMedicine({ ...medicine, sellingUnit: event.target.value })}
              />
            </label>
            <label>
              Reorder level
              <input
                min="0"
                step="0.001"
                type="number"
                value={medicine.reorderLevel}
                onChange={(event) =>
                  setMedicine({ ...medicine, reorderLevel: Number(event.target.value) })
                }
              />
            </label>
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={medicine.requiresPrescription}
                onChange={(event) =>
                  setMedicine({ ...medicine, requiresPrescription: event.target.checked })
                }
              />{' '}
              Requires prescription
            </label>
            <button
              className="primary-button compact"
              disabled={saving || categories.length === 0}
              type="submit"
            >
              Save medicine
            </button>
          </form>
        </div>
      )}
      <form className="catalogue-toolbar" onSubmit={(event) => void submitSearch(event)}>
        <label className="search-field">
          <span className="sr-only">Search medicines</span>
          <input
            placeholder="Search by brand or generic name"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
        </label>
        <button className="secondary-button" type="submit">
          Search
        </button>
      </form>
      <div className="table-wrap">
        {loading ? (
          <p className="table-message">Loading medicines…</p>
        ) : medicines.length === 0 ? (
          <p className="table-message">
            No medicines found. {canManage ? 'Add the first medicine above.' : ''}
          </p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Medicine</th>
                <th>Category</th>
                <th>Form / unit</th>
                <th>Prescription</th>
                <th>Reorder level</th>
                <th>Status</th>
                {canManage && <th>Action</th>}
              </tr>
            </thead>
            <tbody>
              {medicines.map((item) => (
                <tr key={item.id}>
                  <td>
                    <strong>{item.name}</strong>
                    <span className="cell-note">
                      {[item.genericName, item.strength].filter(Boolean).join(' · ') || '—'}
                    </span>
                  </td>
                  <td>{item.categoryName}</td>
                  <td>
                    {item.dosageForm} / {item.sellingUnit}
                  </td>
                  <td>{item.requiresPrescription ? 'Required' : 'Not required'}</td>
                  <td>{item.reorderLevel}</td>
                  <td>
                    <span className={`pill ${item.isActive ? 'active' : ''}`}>
                      {item.isActive ? 'Active' : 'Inactive'}
                    </span>
                  </td>
                  {canManage && (
                    <td>
                      <button
                        className="text-button"
                        type="button"
                        onClick={() => void toggleMedicine(item)}
                      >
                        {item.isActive ? 'Deactivate' : 'Activate'}
                      </button>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </section>
  )
}
