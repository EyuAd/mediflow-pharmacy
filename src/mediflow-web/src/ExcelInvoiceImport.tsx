import { useEffect, useRef, useState } from 'react'
import type { MedicineSummary } from './api'
import {
  rowProblem,
  subtotalWarning,
  suggestedMedicines,
  type InvoiceRow,
  type PurchaseLine,
} from './invoiceImport'
import {
  blankMapping,
  cellText,
  fields,
  guessMapping,
  mappingProblem,
  mapExcelRows,
  type ColumnMap,
  type ExcelSheet,
} from './excelImport'
import { readWorkbook } from './excelReader'

export function ExcelInvoiceImport({
  medicines,
  onApply,
  disabled,
}: {
  medicines: MedicineSummary[]
  onApply: (rows: PurchaseLine[]) => void
  disabled: boolean
}) {
  const [sheets, setSheets] = useState<ExcelSheet[]>([])
  const [sheetIndex, setSheetIndex] = useState(0)
  const [headerRow, setHeaderRow] = useState(1)
  const [endRow, setEndRow] = useState(1)
  const [mapping, setMapping] = useState<ColumnMap>(blankMapping)
  const [dateOrder, setDateOrder] = useState<'MDY' | 'DMY'>('DMY')
  const [rows, setRows] = useState<InvoiceRow[]>([])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [status, setStatus] = useState('')
  const [confirmed, setConfirmed] = useState(false)
  const [fileName, setFileName] = useState('')
  const controller = useRef<AbortController | null>(null)
  const applied = useRef(new Set<string>())
  const reviewKey = useRef('')
  const sheet = sheets[sheetIndex]
  useEffect(() => () => controller.current?.abort(), [])

  function configure(next: ExcelSheet[], index: number) {
    setSheetIndex(index)
    setHeaderRow(1)
    setEndRow(next[index]?.data.length || 1)
    setMapping(guessMapping(next[index]?.data[0] || []))
    setRows([])
    setConfirmed(false)
    setError('')
  }
  async function open(file: File | undefined) {
    if (!file) return
    controller.current?.abort()
    const abort = new AbortController()
    controller.current = abort
    setBusy(true)
    setError('')
    setStatus('')
    setRows([])
    setSheets([])
    setConfirmed(false)
    setFileName(file.name)
    try {
      const next = await readWorkbook(file, abort.signal)
      if (abort.signal.aborted) return
      setSheets(next)
      configure(next, 0)
    } catch (reason) {
      if (!abort.signal.aborted)
        setError(reason instanceof Error ? reason.message : 'Could not open the workbook.')
    } finally {
      if (!abort.signal.aborted) setBusy(false)
    }
  }
  function preview() {
    setError('')
    setConfirmed(false)
    try {
      if (!sheet) return
      const proposed = mapExcelRows(sheet, headerRow, endRow, mapping, dateOrder)
      const key = JSON.stringify(proposed)
      if (applied.current.has(key))
        throw new Error('These worksheet rows were already added in this session.')
      reviewKey.current = key
      setRows(proposed)
      setStatus(
        `${proposed.length} non-empty rows loaded. Remove headings or totals, match each medicine, and check quantities and prices.`,
      )
    } catch (reason) {
      setRows([])
      setError(reason instanceof Error ? reason.message : 'Could not prepare the preview.')
    }
  }
  function edit(index: number, patch: Partial<InvoiceRow>) {
    setConfirmed(false)
    setRows((current) =>
      current.map((row, i) => (i === index ? { ...row, ...patch, reviewed: false } : row)),
    )
  }
  function apply() {
    if (busy || disabled || !confirmed || !rows.length || rows.some((row) => rowProblem(row)))
      return
    try {
      for (const row of rows)
        if (!medicines.some((item) => item.id === row.medicineId && item.isActive))
          throw new Error('Choose an active catalogue medicine for every row.')
      onApply(
        rows.map(({ medicineId, batchNumber, expiryDate, quantity, unitCost, sellingPrice }) => ({
          medicineId,
          batchNumber: batchNumber.trim(),
          expiryDate,
          quantity,
          unitCost: unitCost.trim().replaceAll(',', ''),
          sellingPrice: sellingPrice.trim().replaceAll(',', ''),
        })),
      )
      applied.current.add(reviewKey.current)
      setRows([])
      setConfirmed(false)
      setStatus(
        'Reviewed rows added to the purchase below. Select the supplier and invoice reference, then receive stock.',
      )
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Could not add the rows.')
    }
  }

  return (
    <section className="invoice-import" aria-labelledby="invoice-import-title">
      <h3 id="invoice-import-title">Import an Excel invoice</h3>
      <p>
        Read the supplier’s .xlsx file offline. The file stays on this computer. Stock changes only
        after you receive the purchase.
      </p>
      <fieldset disabled={disabled || busy || rows.length > 0}>
        <label>
          Supplier Excel file (.xlsx, up to 5 MB)
          <input
            type="file"
            accept=".xlsx"
            onChange={(event) => {
              void open(event.target.files?.[0])
              event.target.value = ''
            }}
          />
        </label>
        {sheet && (
          <>
            <p>{fileName}</p>
            <label>
              Worksheet
              <select
                value={sheetIndex}
                onChange={(event) => configure(sheets, Number(event.target.value))}
              >
                {sheets.map((item, index) => (
                  <option value={index} key={index}>
                    {item.sheet}
                  </option>
                ))}
              </select>
            </label>
            <div className="invoice-review-fields">
              <label>
                Header row
                <input
                  type="number"
                  min="1"
                  max={sheet.data.length}
                  value={headerRow}
                  onChange={(event) => {
                    const value = Number(event.target.value)
                    setHeaderRow(value)
                    setMapping(guessMapping(sheet.data[value - 1] || []))
                  }}
                />
              </label>
              <label>
                Last data row (exclude totals)
                <input
                  type="number"
                  min={headerRow + 1}
                  max={sheet.data.length}
                  value={endRow}
                  onChange={(event) => setEndRow(Number(event.target.value))}
                />
              </label>
              <label>
                Text date format (Gregorian calendar)
                <select
                  value={dateOrder}
                  onChange={(event) => setDateOrder(event.target.value as 'MDY' | 'DMY')}
                >
                  <option value="DMY">Day / month / year</option>
                  <option value="MDY">Month / day / year</option>
                </select>
              </label>
            </div>
            <p className="muted">
              Excel dates and YYYY-MM-DD are supported. Keep batches as Text in Excel to preserve
              leading zeros. Recalculate and save formulas before import; saved results are read,
              not recalculated.
            </p>
            <details open>
              <summary>Worksheet preview (first 12 rows)</summary>
              <div className="table-wrap">
                <table>
                  <tbody>
                    {sheet.data.slice(0, 12).map((cells, i) => (
                      <tr key={i}>
                        <th>Row {i + 1}</th>
                        {cells.map((cell, j) => (
                          <td key={j}>{cellText(cell)}</td>
                        ))}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </details>
            <h4>Match the supplier’s columns</h4>
            <div className="invoice-review-fields">
              {fields.map(([key, label, required]) => (
                <label key={key}>
                  {label}
                  {required ? ' (required)' : ' (optional)'}
                  <select
                    value={mapping[key]}
                    onChange={(event) =>
                      setMapping((current) => ({ ...current, [key]: Number(event.target.value) }))
                    }
                  >
                    <option value={-1}>Not mapped</option>
                    {(sheet.data[headerRow - 1] || []).map((cell, index) => (
                      <option key={index} value={index}>
                        Column {index + 1}: {cellText(cell) || '(blank)'}
                      </option>
                    ))}
                  </select>
                </label>
              ))}
            </div>
            {mappingProblem(mapping) && <p className="muted">{mappingProblem(mapping)}</p>}
            <button
              type="button"
              className="secondary-button"
              disabled={!!mappingProblem(mapping)}
              onClick={preview}
            >
              Preview import
            </button>
          </>
        )}
      </fieldset>
      {busy && (
        <button
          type="button"
          className="secondary-button"
          onClick={() => {
            controller.current?.abort()
            setBusy(false)
            setStatus('Reading cancelled.')
          }}
        >
          Cancel reading
        </button>
      )}
      {status && <p role="status">{status}</p>}
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
      {rows.length > 0 && (
        <>
          <button
            type="button"
            className="secondary-button"
            disabled={disabled}
            onClick={() => {
              setRows([])
              setConfirmed(false)
              setStatus('Review discarded. Existing purchase lines were kept.')
            }}
          >
            Discard review and change mapping
          </button>
          <p>
            <strong>Review required:</strong> match the correct medicine and strength. Convert
            supplier packs to the medicine’s selling units and adjust cost per unit. Add missing
            medicines in the catalogue before importing. Enter your selling prices.
          </p>
          {rows.map((row, index) => {
            const medicine = medicines.find((item) => item.id === row.medicineId)
            const suggestions = suggestedMedicines(row.description, medicines)
            return (
              <fieldset key={index} className="invoice-review-row" disabled={busy || disabled}>
                <legend>Invoice row {index + 1}</legend>
                <p>
                  <strong>Supplier description:</strong>{' '}
                  {row.description || 'Not provided — choose the medicine below.'}
                </p>
                <p className="muted">
                  Supplier unit: {row.invoiceUnit || 'Not provided'} · Invoice subtotal:{' '}
                  {row.subtotal || 'Not provided'} ETB
                </p>
                <details>
                  <summary>Original worksheet row</summary>
                  <p>{row.source || 'Manually added row'}</p>
                </details>
                <div className="invoice-review-fields">
                  <label>
                    Catalogue medicine (row {index + 1})
                    <select
                      aria-label={`Catalogue medicine (row ${index + 1})`}
                      value={row.medicineId}
                      onChange={(event) => edit(index, { medicineId: event.target.value })}
                    >
                      <option value="">Choose a medicine — verify strength and unit</option>
                      {suggestions.length > 0 && (
                        <optgroup label="Possible matches — verify strength and unit">
                          {suggestions.map((item) => (
                            <option key={item.id} value={item.id}>
                              {item.name} {item.strength} — {item.sellingUnit}
                            </option>
                          ))}
                        </optgroup>
                      )}
                      {medicines
                        .filter(
                          (item) =>
                            item.isActive &&
                            !suggestions.some((candidate) => candidate.id === item.id),
                        )
                        .map((item) => (
                          <option key={item.id} value={item.id}>
                            {item.name} {item.strength} — {item.sellingUnit}
                          </option>
                        ))}
                    </select>
                  </label>
                  <label>
                    Batch number (row {index + 1})
                    <input
                      maxLength={100}
                      value={row.batchNumber}
                      onChange={(event) => edit(index, { batchNumber: event.target.value })}
                    />
                  </label>
                  <label>
                    Expiry date (row {index + 1})
                    <input
                      type="date"
                      value={row.expiryDate}
                      onChange={(event) => edit(index, { expiryDate: event.target.value })}
                    />
                  </label>
                  <label>
                    Quantity in {medicine?.sellingUnit || 'selling units'} (row {index + 1})
                    <input
                      inputMode="decimal"
                      value={row.quantity}
                      onChange={(event) => edit(index, { quantity: event.target.value })}
                    />
                  </label>
                  <label>
                    Cost per selling unit (ETB, row {index + 1})
                    <input
                      inputMode="decimal"
                      value={row.unitCost}
                      onChange={(event) => edit(index, { unitCost: event.target.value })}
                    />
                  </label>
                  <label>
                    Selling price per unit (ETB, row {index + 1})
                    <input
                      inputMode="decimal"
                      value={row.sellingPrice}
                      onChange={(event) => edit(index, { sellingPrice: event.target.value })}
                    />
                  </label>
                </div>
                {subtotalWarning(row) && <p className="error">{subtotalWarning(row)}</p>}
                <label className="invoice-check">
                  <input
                    type="checkbox"
                    checked={row.reviewed}
                    onChange={(event) => {
                      setConfirmed(false)
                      setRows((current) =>
                        current.map((item, i) =>
                          i === index ? { ...item, reviewed: event.target.checked } : item,
                        ),
                      )
                    }}
                  />
                  I checked this row against the spreadsheet, including units, batch, expiry and
                  prices.
                </label>
                {rowProblem(row) && <p className="muted">{rowProblem(row)}</p>}
                <button
                  type="button"
                  className="text-button"
                  onClick={() => {
                    setRows((current) => current.filter((_, i) => i !== index))
                    setConfirmed(false)
                  }}
                >
                  Remove row {index + 1}
                </button>
              </fieldset>
            )
          })}

          <label className="invoice-check">
            <input
              type="checkbox"
              checked={confirmed}
              disabled={disabled}
              onChange={(event) => setConfirmed(event.target.checked)}
            />
            I checked all selected rows and unit conversions, removed totals, and confirmed this
            invoice has not already been received.
          </label>
          <button
            type="button"
            className="primary-button compact"
            disabled={disabled || !confirmed || !rows.length || rows.some((row) => rowProblem(row))}
            onClick={apply}
          >
            Add reviewed rows to purchase
          </button>
        </>
      )}
    </section>
  )
}
