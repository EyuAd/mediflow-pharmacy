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
  barcode: '',
}

export function Catalogue({
  canManage,
  productKind = 'Medicine',
}: {
  canManage: boolean
  productKind?: 'Medicine' | 'Cosmetic'
}) {
  const cosmetic = productKind === 'Cosmetic'
  const singular = cosmetic ? 'cosmetic' : 'medicine'
  const plural = cosmetic ? 'cosmetics' : 'medicines'
  const [categories, setCategories] = useState<CategorySummary[]>([])
  const [medicines, setMedicines] = useState<MedicineSummary[]>([])
  const [search, setSearch] = useState('')
  const [categoryName, setCategoryName] = useState('')
  const [medicine, setMedicine] = useState<SaveMedicineInput>(emptyMedicine)
  const [editingMedicineId, setEditingMedicineId] = useState<string | null>(null)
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
        setMedicines(
          medicineItems.filter((item) => (item.productKind ?? 'Medicine') === productKind),
        )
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
    [canManage, productKind],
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

  async function saveMedicine(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError('')
    try {
      const input = {
        ...medicine,
        productKind,
        requiresPrescription: cosmetic ? false : medicine.requiresPrescription,
      }
      if (editingMedicineId) await catalogueApi.updateMedicine(editingMedicineId, input)
      else await catalogueApi.createMedicine(input)
      setMedicine({ ...emptyMedicine, categoryId: medicine.categoryId })
      setEditingMedicineId(null)
      setSearch('')
      await load('')
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not create the medicine.')
    } finally {
      setSaving(false)
    }
  }

  function editMedicine(item: MedicineSummary) {
    setEditingMedicineId(item.id)
    setMedicine({
      categoryId: item.categoryId,
      name: item.name,
      genericName: item.genericName,
      strength: item.strength,
      dosageForm: item.dosageForm,
      sellingUnit: item.sellingUnit,
      requiresPrescription: item.requiresPrescription,
      reorderLevel: item.reorderLevel,
      barcode: item.barcode,
      brand: item.brand,
      size: item.size,
      shade: item.shade,
    })
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function cancelEdit() {
    setEditingMedicineId(null)
    setMedicine({
      ...emptyMedicine,
      categoryId: categories.find((item) => item.isActive)?.id ?? '',
    })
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
          <h2 id="catalogue-title">{cosmetic ? 'Cosmetics catalogue' : 'Medicine catalogue'}</h2>
        </div>
        <span className="count-chip">
          {medicines.length} {medicines.length === 1 ? singular : plural}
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
              <p className="muted">Group products for faster lookup.</p>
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
          <form className="medicine-form" onSubmit={(event) => void saveMedicine(event)}>
            <div className="form-title">
              <h3>{editingMedicineId ? `Edit ${singular}` : `Add ${singular}`}</h3>
              <p className="muted">
                Scan or type the package barcode. Record batches and prices when receiving
                purchases.
                {cosmetic &&
                  ' Cosmetics are sent through the pharmacist queue. Batch and expiry details are required when receiving stock.'}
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
              {cosmetic ? 'Cosmetic product name' : 'Brand or medicine name'}
              <input
                required
                minLength={2}
                value={medicine.name}
                onChange={(event) => setMedicine({ ...medicine, name: event.target.value })}
              />
            </label>
            {!cosmetic && (
              <label>
                Generic name
                <input
                  value={medicine.genericName ?? ''}
                  onChange={(event) =>
                    setMedicine({ ...medicine, genericName: event.target.value })
                  }
                />
              </label>
            )}
            {!cosmetic && (
              <label>
                Strength
                <input
                  placeholder="e.g., 500 mg"
                  value={medicine.strength ?? ''}
                  onChange={(event) => setMedicine({ ...medicine, strength: event.target.value })}
                />
              </label>
            )}
            {cosmetic && (
              <>
                <label>
                  Brand (optional)
                  <input
                    maxLength={160}
                    value={medicine.brand ?? ''}
                    onChange={(event) => setMedicine({ ...medicine, brand: event.target.value })}
                  />
                </label>
                <label>
                  Size (optional)
                  <input
                    maxLength={80}
                    placeholder="e.g., 200 ml"
                    value={medicine.size ?? ''}
                    onChange={(event) => setMedicine({ ...medicine, size: event.target.value })}
                  />
                </label>
                <label>
                  Shade (optional)
                  <input
                    maxLength={80}
                    value={medicine.shade ?? ''}
                    onChange={(event) => setMedicine({ ...medicine, shade: event.target.value })}
                  />
                </label>
              </>
            )}
            <label>
              {cosmetic ? 'Product form' : 'Dosage form'}
              <input
                required
                placeholder={cosmetic ? 'e.g., cream' : 'e.g., tablet'}
                value={medicine.dosageForm}
                onChange={(event) => setMedicine({ ...medicine, dosageForm: event.target.value })}
              />
            </label>
            <label>
              Selling unit
              <input
                required
                placeholder={cosmetic ? 'e.g., bottle' : 'e.g., tablet'}
                value={medicine.sellingUnit}
                onChange={(event) => setMedicine({ ...medicine, sellingUnit: event.target.value })}
              />
            </label>
            <label>
              Barcode (optional)
              <input
                minLength={4}
                maxLength={128}
                autoComplete="off"
                placeholder="Scan the package barcode"
                value={medicine.barcode ?? ''}
                onChange={(event) => setMedicine({ ...medicine, barcode: event.target.value })}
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
            {!cosmetic && (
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
            )}
            <div className="form-actions">
              <button
                className="primary-button compact"
                disabled={saving || categories.length === 0}
                type="submit"
              >
                {editingMedicineId ? `Update ${singular}` : `Save ${singular}`}
              </button>
              {editingMedicineId && (
                <button className="secondary-button" type="button" onClick={cancelEdit}>
                  Cancel
                </button>
              )}
            </div>
          </form>
        </div>
      )}
      <form className="catalogue-toolbar" onSubmit={(event) => void submitSearch(event)}>
        <label className="search-field">
          <span className="sr-only">Search {plural}</span>
          <input
            placeholder="Search by name or barcode"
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
          <p className="table-message">Loading {plural}…</p>
        ) : medicines.length === 0 ? (
          <p className="table-message">
            No {plural} found. {canManage ? `Add the first ${singular} above.` : ''}
          </p>
        ) : (
          <table className="catalogue-table">
            <thead>
              <tr>
                <th>{cosmetic ? 'Cosmetic' : 'Medicine'}</th>
                <th>Category</th>
                <th>Form / unit</th>
                <th>Barcode</th>
                {!cosmetic && <th>Prescription</th>}
                <th>Reorder level</th>
                <th>Status</th>
                {canManage && <th className="table-actions">Actions</th>}
              </tr>
            </thead>
            <tbody>
              {medicines.map((item) => (
                <tr key={item.id}>
                  <td>
                    <strong>{item.name}</strong>
                    <span className="cell-note">
                      {(cosmetic
                        ? [item.brand, item.size, item.shade]
                        : [item.genericName, item.strength]
                      )
                        .filter(Boolean)
                        .join(' · ') || '—'}
                    </span>
                  </td>
                  <td>{item.categoryName}</td>
                  <td>
                    {item.dosageForm} / {item.sellingUnit}
                  </td>
                  <td>{item.barcode ?? 'Not assigned'}</td>
                  {!cosmetic && <td>{item.requiresPrescription ? 'Required' : 'Not required'}</td>}
                  <td>{item.reorderLevel}</td>
                  <td>
                    <span className={`pill ${item.isActive ? 'active' : ''}`}>
                      {item.isActive ? 'Active' : 'Inactive'}
                    </span>
                  </td>
                  {canManage && (
                    <td>
                      <div className="row-actions">
                        <button
                          className="text-button"
                          type="button"
                          onClick={() => editMedicine(item)}
                        >
                          Edit
                        </button>
                        <button
                          className="text-button"
                          type="button"
                          onClick={() => void toggleMedicine(item)}
                        >
                          {item.isActive ? 'Deactivate' : 'Activate'}
                        </button>
                      </div>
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
