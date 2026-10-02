import { useMemo, useState } from 'react'
import type { BatchStockSummary, MedicineSummary } from './api'

export function DispensingSearch({
  medicines,
  batches,
  onAdd,
  disabled,
}: {
  medicines: MedicineSummary[]
  batches: BatchStockSummary[]
  onAdd: (medicine: MedicineSummary) => void
  disabled: boolean
}) {
  const [query, setQuery] = useState('')
  const [productKind, setProductKind] = useState('All')
  const term = query.trim().toLowerCase()
  const results = useMemo(() => {
    if (!term) return []
    return medicines
      .filter(
        (medicine) =>
          medicine.isActive &&
          (productKind === 'All' || (medicine.productKind ?? 'Medicine') === productKind),
      )
      .map((medicine) => {
        const stock = batches
          .filter((batch) => batch.medicineId === medicine.id)
          .sort((a, b) => a.expiryDate.localeCompare(b.expiryDate))
        const nameMatches = [
          medicine.name,
          medicine.genericName,
          medicine.strength,
          medicine.barcode,
          medicine.brand,
          medicine.size,
          medicine.shade,
        ].some((value) => value?.toLowerCase().includes(term))
        const matchingBatches = stock.filter((batch) =>
          batch.batchNumber.toLowerCase().includes(term),
        )
        return {
          medicine,
          stock: nameMatches ? stock : matchingBatches,
          matches: nameMatches || matchingBatches.length > 0,
        }
      })
      .filter((result) => result.matches)
  }, [medicines, batches, term, productKind])

  return (
    <section className="dispensing-search" aria-labelledby="medicine-search-title">
      <h3 id="medicine-search-title">Find medicines or cosmetics</h3>
      <label>
        Product section
        <select value={productKind} onChange={(event) => setProductKind(event.target.value)}>
          <option value="All">All products</option>
          <option value="Medicine">Medicines</option>
          <option value="Cosmetic">Cosmetics</option>
        </select>
      </label>
      <label>
        Search by product name or batch number
        <input
          type="search"
          autoComplete="off"
          maxLength={128}
          placeholder="Type a brand, generic name, batch number, or barcode"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
        />
      </label>
      <p className="muted">
        Batch numbers help you find the product. Adding it uses earliest-expiring unexpired stock
        when submitted. Stock on hand includes quantities reserved for unpaid sales.
      </p>
      {term && (
        <p role="status">
          {results.length === 0
            ? 'No matching products or batches found.'
            : `${results.length} matching ${results.length === 1 ? 'product' : 'products'}${results.length > 20 ? ' — showing the first 20; refine your search.' : '.'}`}
        </p>
      )}
      {results.slice(0, 20).map(({ medicine, stock }) => (
        <article className="medicine-search-result" key={medicine.id}>
          <div className="medicine-search-heading">
            <div>
              <strong>
                {medicine.name} {medicine.strength}
              </strong>
              <p className="muted">
                {[
                  medicine.productKind === 'Cosmetic' ? 'Cosmetic' : null,
                  medicine.brand,
                  medicine.size,
                  medicine.shade,
                  medicine.genericName,
                  medicine.dosageForm,
                ]
                  .filter(Boolean)
                  .join(' · ')}
              </p>
            </div>
            <button
              type="button"
              className="secondary-button"
              disabled={disabled}
              aria-label={`Add ${medicine.name} ${medicine.strength || ''} to sale`.replace(
                /\s+/g,
                ' ',
              )}
              onClick={() => onAdd(medicine)}
            >
              Add to sale
            </button>
          </div>
          {stock.length === 0 ? (
            <p className="muted">No batches recorded.</p>
          ) : (
            <ul className="medicine-search-batches">
              {stock.map((batch) => (
                <li key={batch.batchId}>
                  <strong>Batch {batch.batchNumber}</strong>
                  <span>Expiry: {batch.expiryDate}</span>
                  <span>
                    On hand: {batch.quantityOnHand} {medicine.sellingUnit}
                  </span>
                  {batch.isExpired && <span className="error">Expired — cannot be dispensed</span>}
                  {!batch.isExpired && batch.quantityOnHand <= 0 && (
                    <span className="muted">Out of stock</span>
                  )}
                </li>
              ))}
            </ul>
          )}
        </article>
      ))}
    </section>
  )
}
