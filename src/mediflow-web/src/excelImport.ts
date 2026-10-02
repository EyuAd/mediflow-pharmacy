import { emptyInvoiceRow, invoiceDate, type InvoiceRow } from './invoiceImport'

export type NumericCell = { numericText: string }
export type ExcelCell = string | boolean | Date | NumericCell | null
export type ExcelSheet = { sheet: string; data: ExcelCell[][] }
export const fields = [
  ['description', 'Medicine description', true],
  ['batchNumber', 'Batch number', true],
  ['expiryDate', 'Expiry date', true],
  ['quantity', 'Quantity', true],
  ['unitCost', 'Unit cost (ETB)', true],
  ['sellingPrice', 'Selling price (ETB)', false],
  ['invoiceUnit', 'Supplier unit', false],
  ['subtotal', 'Line subtotal (ETB)', false],
] as const
export type Field = (typeof fields)[number][0]
export type ColumnMap = Record<Field, number>
export const blankMapping = (): ColumnMap =>
  Object.fromEntries(fields.map(([key]) => [key, -1])) as ColumnMap
const aliases: Record<Field, string[]> = {
  description: [
    'description',
    'medicine',
    'medicine name',
    'product',
    'product name',
    'item description',
    'medicine description',
  ],
  batchNumber: ['batch', 'batch number', 'batch no', 'lot', 'lot number'],
  expiryDate: ['expiry', 'expiry date', 'expiration date', 'exp date', 'exp', 'expiry mm yyyy'],
  quantity: ['quantity', 'qty'],
  unitCost: ['unit cost', 'unit price', 'price', 'purchase price', 'cost', 'unitprice birr'],
  sellingPrice: ['selling price', 'retail price'],
  invoiceUnit: ['unit', 'uom', 'pack'],
  subtotal: ['subtotal', 'sub total', 'line total', 'amount', 'linetotal birr'],
}
export function cellText(value: ExcelCell | undefined): string {
  if (value === null || value === undefined) return ''
  if (value instanceof Date)
    return Number.isNaN(value.getTime()) ? '' : value.toISOString().slice(0, 10)
  if (typeof value === 'object') return value.numericText
  return String(value).trim()
}
export function guessMapping(header: ExcelCell[]): ColumnMap {
  const normalized = header.map((cell) =>
    cellText(cell)
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, ' ')
      .trim(),
  )
  return Object.fromEntries(
    fields.map(([key]) => [key, normalized.findIndex((text) => aliases[key].includes(text))]),
  ) as ColumnMap
}
export function mappingProblem(mapping: ColumnMap): string | null {
  const missing = fields.filter(([key, , required]) => required && mapping[key] < 0)
  if (missing.length) return `Choose columns for: ${missing.map(([, label]) => label).join(', ')}.`
  const used = Object.values(mapping).filter((value) => value >= 0)
  if (new Set(used).size !== used.length) return 'Choose a different column for each field.'
  return null
}
export function excelDate(value: ExcelCell | undefined, order: 'MDY' | 'DMY'): string {
  const text = cellText(value)
  const iso = /^(20\d{2})-(\d{2})-(\d{2})$/.exec(text)
  if (iso) return invoiceDate(`${iso[2]}/${iso[3]}/${iso[1]}`, 'MDY')
  // Unformatted numeric dates are intentionally not guessed.
  return invoiceDate(text, order)
}
export function mapExcelRows(
  sheet: ExcelSheet,
  headerRow: number,
  endRow: number,
  mapping: ColumnMap,
  order: 'MDY' | 'DMY',
): InvoiceRow[] {
  const problem = mappingProblem(mapping)
  if (problem) throw new Error(problem)
  if (
    !Number.isInteger(headerRow) ||
    !Number.isInteger(endRow) ||
    headerRow < 1 ||
    endRow <= headerRow ||
    endRow > sheet.data.length
  )
    throw new Error('Choose a header row and a last data row within this worksheet.')
  const rows: InvoiceRow[] = []
  for (let i = headerRow; i < endRow; i++) {
    const cells = sheet.data[i]
    if (cells.every((cell) => !cellText(cell))) continue
    if (rows.length >= 100)
      throw new Error('A purchase supports at most 100 items. Reduce the last data row.')
    const row = emptyInvoiceRow()
    for (const [key] of fields) row[key] = cellText(cells[mapping[key]])
    row.expiryDate = excelDate(cells[mapping.expiryDate], order)
    const numericBatch =
      typeof cells[mapping.batchNumber] === 'object' &&
      cells[mapping.batchNumber] !== null &&
      !(cells[mapping.batchNumber] instanceof Date)
    row.source = `${sheet.sheet}, row ${i + 1}: ${cells.map(cellText).join(' | ')}${numericBatch ? ' — Batch stored as a number: verify any leading zeros against the supplier file.' : ''}`
    rows.push(row)
  }
  if (!rows.length) throw new Error('No data rows found in the selected range.')
  return rows
}
export function validateSheets(sheets: ExcelSheet[]): ExcelSheet[] {
  if (!sheets.length || sheets.length > 20) throw new Error('Use a workbook with 1–20 worksheets.')
  for (const sheet of sheets) {
    if (
      sheet.data.length > 2000 ||
      sheet.data.some((row) => row.length > 64 || row.some((cell) => cellText(cell).length > 2000))
    )
      throw new Error(
        'Workbook is too large. Use at most 2,000 rows, 64 columns, and 2,000 characters per cell.',
      )
  }
  return sheets
}
