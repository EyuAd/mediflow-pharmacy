import type { MedicineSummary } from './api'

export function normalizeBarcode(value: string): string {
  return value.trim()
}

export function findMedicineByBarcode(
  medicines: MedicineSummary[],
  value: string,
): MedicineSummary | undefined {
  const barcode = normalizeBarcode(value)
  if (!barcode) return undefined
  return medicines.find((medicine) => medicine.isActive && medicine.barcode === barcode)
}
