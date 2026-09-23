import { describe, expect, it } from 'vitest'
import type { MedicineSummary } from './api'
import { findMedicineByBarcode, normalizeBarcode } from './barcode'

const medicine = (barcode: string | null, isActive = true): MedicineSummary => ({
  id: barcode ?? 'without-barcode',
  categoryId: 'category',
  categoryName: 'Pain relief',
  name: 'Paracetamol',
  genericName: null,
  strength: '500 mg',
  dosageForm: 'Tablet',
  sellingUnit: 'Tablet',
  requiresPrescription: false,
  reorderLevel: 5,
  barcode,
  isActive,
})

describe('barcode matching', () => {
  it('removes the scanner enter suffix and surrounding whitespace', () => {
    expect(normalizeBarcode(' 8901234567890\r\n')).toBe('8901234567890')
  })

  it('matches only an active medicine with the exact barcode', () => {
    const medicines = [medicine('8901234567890'), medicine('INACTIVE', false)]
    expect(findMedicineByBarcode(medicines, '8901234567890\n')?.name).toBe('Paracetamol')
    expect(findMedicineByBarcode(medicines, 'inactive')).toBeUndefined()
    expect(findMedicineByBarcode(medicines, 'UNKNOWN')).toBeUndefined()
  })
})
