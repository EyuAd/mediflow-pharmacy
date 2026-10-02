export type PurchaseLine = {
  medicineId: string
  batchNumber: string
  expiryDate: string
  quantity: string
  unitCost: string
  sellingPrice: string
}

export type InvoiceRow = PurchaseLine & {
  description: string
  invoiceUnit: string
  source: string
  subtotal: string
  reviewed: boolean
}

export const emptyInvoiceRow = (): InvoiceRow => ({
  medicineId: '',
  batchNumber: '',
  expiryDate: '',
  quantity: '',
  unitCost: '',
  sellingPrice: '',
  description: '',
  invoiceUnit: '',
  source: '',
  subtotal: '',
  reviewed: false,
})

// Return integer cents, never infer decimal places or repair source digits.
export function moneyMinor(value: string): number | null {
  if (!/^(?:\d+|\d{1,3}(?:,\d{3})+)(?:\.\d{1,2})?$/.test(value.trim())) return null
  const [whole, fraction = ''] = value.trim().replaceAll(',', '').split('.')
  const result = Number(whole) * 100 + Number(fraction.padEnd(2, '0'))
  return Number.isSafeInteger(result) ? result : null
}

export function invoiceDate(value: string, order: 'MDY' | 'DMY'): string {
  const match = value.match(/^(\d{1,2})[/.-](\d{1,2})[/.-](20\d{2})$/)
  if (!match) return ''
  const month = Number(match[order === 'MDY' ? 1 : 2])
  const day = Number(match[order === 'MDY' ? 2 : 1])
  const year = Number(match[3])
  const date = new Date(Date.UTC(year, month - 1, day))
  if (
    date.getUTCFullYear() !== year ||
    date.getUTCMonth() !== month - 1 ||
    date.getUTCDate() !== day
  )
    return ''
  return `${year}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

export function rowProblem(row: InvoiceRow): string | null {
  if (!row.medicineId) return 'Choose the catalogue medicine.'
  if (!row.batchNumber.trim() || row.batchNumber.trim().length > 100)
    return 'Enter a batch number of 1 to 100 characters.'
  if (
    !/^20\d{2}-\d{2}-\d{2}$/.test(row.expiryDate) ||
    invoiceDate(
      `${row.expiryDate.slice(5, 7)}/${row.expiryDate.slice(8, 10)}/${row.expiryDate.slice(0, 4)}`,
      'MDY',
    ) !== row.expiryDate
  )
    return 'Enter a valid expiry date.'
  if (
    !/^\d+(?:\.\d{1,3})?$/.test(row.quantity) ||
    Number(row.quantity) <= 0 ||
    Number(row.quantity) > 100000000
  )
    return 'Enter a positive quantity with at most three decimal places.'
  if (moneyMinor(row.unitCost) === null || moneyMinor(row.sellingPrice) === null)
    return 'Enter purchase cost and selling price with at most two decimal places.'
  if (!row.reviewed) return 'Review this row against the spreadsheet and confirm its selling units.'
  return null
}

export function subtotalWarning(row: InvoiceRow): string | null {
  const cost = moneyMinor(row.unitCost)
  const total = moneyMinor(row.subtotal)
  if (cost === null || total === null || !/^\d+(?:\.\d{1,3})?$/.test(row.quantity)) return null
  const [whole, fraction = ''] = row.quantity.split('.')
  const thousandths = BigInt(whole) * 1000n + BigInt(fraction.padEnd(3, '0'))
  const calculated = (BigInt(cost) * thousandths + 500n) / 1000n
  return calculated !== BigInt(total)
    ? 'Quantity × cost does not match the invoice subtotal. Check the values and any unit conversion.'
    : null
}
import type { MedicineSummary } from './api'

export function suggestedMedicines(
  description: string,
  medicines: MedicineSummary[],
): MedicineSummary[] {
  const normalize = (value: string) =>
    value
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, ' ')
      .trim()
  const text = ` ${normalize(description)} `
  return medicines
    .filter(
      (medicine) =>
        medicine.isActive &&
        [medicine.name, medicine.genericName]
          .filter((name): name is string => Boolean(name))
          .some((name) => {
            const normalized = normalize(name)
            return normalized.length >= 4 && text.includes(` ${normalized} `)
          }),
    )
    .slice(0, 5)
}
