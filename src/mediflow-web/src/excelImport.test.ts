import { describe, expect, it } from 'vitest'
import {
  cellText,
  excelDate,
  guessMapping,
  mappingProblem,
  mapExcelRows,
  validateSheets,
  type ExcelSheet,
} from './excelImport'

const header = [
  'Description',
  'Batch no.',
  'Exp. date',
  'Qty',
  'Price',
  'Selling price',
  'Unit',
  'Subtotal',
]
const mapping = guessMapping(header)
const sheet: ExcelSheet = {
  sheet: 'Invoice',
  data: [
    header,
    [
      'Amoxid',
      '00123',
      new Date('2028-10-31T00:00:00Z'),
      { numericText: '5' },
      { numericText: '147.20' },
      null,
      'BOTTLE',
      '736.00',
    ],
  ],
}
describe('Excel invoice mapping', () => {
  it('recognizes master-workbook columns but never invents month-only expiry days', () => {
    const masterHeader = [
      'Medicine/Description',
      'Batch',
      'Expiry (MM/YYYY)',
      'Qty',
      'UnitPrice (Birr)',
      'Unit',
      'LineTotal (Birr)',
    ]
    const masterMapping = guessMapping(masterHeader)
    expect(mappingProblem(masterMapping)).toBeNull()
    const [row] = mapExcelRows(
      {
        sheet: 'AllMedicines',
        data: [masterHeader, ['Example', '001', '10/2028', '2', '100', 'PK', '200']],
      },
      1,
      2,
      masterMapping,
      'MDY',
    )
    expect(row.batchNumber).toBe('001')
    expect(row.expiryDate).toBe('')
    expect(row.reviewed).toBe(false)
    expect(row.unitCost).toBe('100')
  })
  it('maps aliases without auto-approving or selecting a medicine', () => {
    expect(mappingProblem(mapping)).toBeNull()
    const [row] = mapExcelRows(sheet, 1, 2, mapping, 'DMY')
    expect(row).toMatchObject({
      description: 'Amoxid',
      batchNumber: '00123',
      expiryDate: '2028-10-31',
      quantity: '5',
      unitCost: '147.20',
      sellingPrice: '',
      medicineId: '',
      reviewed: false,
    })
    expect(row.source).toContain('row 2')
  })
  it('honours header and last-row selection, retaining totals unless excluded', () => {
    const input = {
      ...sheet,
      data: [['Supplier'], ...sheet.data, ['Total', null, null, null, '736']],
    }
    expect(mapExcelRows(input, 2, 3, mapping, 'DMY')).toHaveLength(1)
    expect(mapExcelRows(input, 2, 4, mapping, 'DMY')).toHaveLength(2)
  })
  it('supports ISO and explicit text date order without inventing invalid dates', () => {
    expect(excelDate('04/01/2029', 'DMY')).toBe('2029-01-04')
    expect(excelDate('04/01/2029', 'MDY')).toBe('2029-04-01')
    expect(excelDate('2028-02-29', 'MDY')).toBe('2028-02-29')
    for (const value of ['2029-02-29', '02/2028', '46700', '31/04/2028'])
      expect(excelDate(value, 'DMY')).toBe('')
  })
  it('preserves exact decimal strings and warns for numeric batch identifiers', () => {
    expect(cellText({ numericText: '999999999999999.99' })).toBe('999999999999999.99')
    const input = {
      ...sheet,
      data: [header, ['Amoxid', { numericText: '123' }, '2028-10-31', '5', '147.20']],
    }
    expect(mapExcelRows(input, 1, 2, mapping, 'DMY')[0].source).toContain(
      'verify any leading zeros',
    )
  })
  it('rejects missing or overlapping mappings and invalid ranges', () => {
    expect(mappingProblem({ ...mapping, batchNumber: -1 })).toContain('Batch')
    expect(mappingProblem({ ...mapping, quantity: mapping.unitCost })).toContain('different column')
    expect(() => mapExcelRows(sheet, 1, 3, mapping, 'DMY')).toThrow('within this worksheet')
  })
  it('skips only blank rows and enforces row/workbook limits without truncation', () => {
    expect(
      mapExcelRows({ ...sheet, data: [header, [], ...sheet.data.slice(1)] }, 1, 3, mapping, 'DMY'),
    ).toHaveLength(1)
    expect(() =>
      mapExcelRows(
        { ...sheet, data: [header, ...Array(501).fill(sheet.data[1])] },
        1,
        502,
        mapping,
        'DMY',
      ),
    ).toThrow('100')
    expect(() => validateSheets([{ sheet: 'Large', data: Array(2001).fill([]) }])).toThrow(
      'too large',
    )
  })
})
