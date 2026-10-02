import { describe, expect, it } from 'vitest'
import {
  emptyInvoiceRow,
  invoiceDate,
  moneyMinor,
  rowProblem,
  subtotalWarning,
  suggestedMedicines,
} from './invoiceImport'

describe('Invoice import review rules', () => {
  it('offers name matches without confusing strengths or selecting automatically', () => {
    const medicines = [
      { id: 'a', name: 'Amoxid', genericName: null, isActive: true },
      { id: 'b', name: 'Amoxid', genericName: null, isActive: false },
    ] as Parameters<typeof suggestedMedicines>[1]
    expect(
      suggestedMedicines('A1 (AMOXID) 250MG/5ML', medicines).map((medicine) => medicine.id),
    ).toEqual(['a'])
  })
  it('uses the explicit date order and rejects invalid calendar dates', () => {
    expect(invoiceDate('04/01/2029', 'MDY')).toBe('2029-04-01')
    expect(invoiceDate('04/01/2029', 'DMY')).toBe('2029-01-04')
    expect(invoiceDate('02/29/2029', 'MDY')).toBe('')
    expect(invoiceDate('02/29/2028', 'MDY')).toBe('2028-02-29')
  })
  it('parses prices as integer cents and rejects ambiguous numbers', () => {
    expect(moneyMinor('1,906.40')).toBe(190640)
    expect(moneyMinor('0.29')).toBe(29)
    for (const value of ['', '12,34', '1O.00', '-2', '2.555', '1e3'])
      expect(moneyMinor(value)).toBeNull()
  })
  it('requires all stock fields and human review and flags subtotal discrepancies', () => {
    const row = {
      ...emptyInvoiceRow(),
      medicineId: 'medicine',
      batchNumber: 'LOT-A',
      expiryDate: '2030-01-01',
      quantity: '2',
      unitCost: '147.20',
      sellingPrice: '160.00',
      subtotal: '294.40',
    }
    expect(rowProblem(row)).toContain('Review')
    expect(rowProblem({ ...row, reviewed: true })).toBeNull()
    expect(rowProblem({ ...row, reviewed: true, quantity: '0' })).toContain('positive')
    expect(subtotalWarning(row)).toBeNull()
    expect(subtotalWarning({ ...row, quantity: '3' })).toContain('does not match')
  })
})
