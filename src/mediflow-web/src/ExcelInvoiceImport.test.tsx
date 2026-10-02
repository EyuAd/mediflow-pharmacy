import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { ExcelInvoiceImport } from './ExcelInvoiceImport'
import { readWorkbook } from './excelReader'
import type { MedicineSummary } from './api'

vi.mock('./excelReader', () => ({ readWorkbook: vi.fn() }))
afterEach(() => {
  cleanup()
  vi.resetAllMocks()
})
const medicines = [
  { id: 'a', name: 'Amoxid', strength: '250 mg', sellingUnit: 'bottle', isActive: true },
] as MedicineSummary[]
const file = new File(['fixture'], 'invoice.xlsx')
async function preview(onApply = vi.fn()) {
  vi.mocked(readWorkbook).mockResolvedValue([
    {
      sheet: 'Invoice',
      data: [
        ['Description', 'Batch', 'Expiry', 'Quantity', 'Cost', 'Selling price'],
        ['Amoxid', '00123', '2028-10-31', '2', '1,000.50', '1,100.00'],
      ],
    },
  ])
  render(<ExcelInvoiceImport medicines={medicines} onApply={onApply} disabled={false} />)
  fireEvent.change(screen.getByLabelText(/Supplier Excel file/), { target: { files: [file] } })
  fireEvent.click(await screen.findByRole('button', { name: 'Preview import' }))
  return onApply
}
it('requires mapping, catalogue selection and explicit review before applying normalized rows', async () => {
  const apply = await preview()
  const button = screen.getByRole('button', { name: 'Add reviewed rows to purchase' })
  expect(button).toBeDisabled()
  expect(apply).not.toHaveBeenCalled()
  fireEvent.change(screen.getByLabelText('Catalogue medicine (row 1)'), { target: { value: 'a' } })
  fireEvent.click(screen.getByLabelText(/I checked this row/))
  fireEvent.click(screen.getByLabelText(/I checked all selected rows/))
  expect(button).toBeEnabled()
  fireEvent.click(button)
  expect(apply).toHaveBeenCalledWith([
    expect.objectContaining({
      medicineId: 'a',
      batchNumber: '00123',
      unitCost: '1000.50',
      sellingPrice: '1100.00',
    }),
  ])
  fireEvent.click(screen.getByRole('button', { name: 'Preview import' }))
  expect(screen.getByRole('alert')).toHaveTextContent('already added')
})
it('resets approval after an edit and retains the review if the purchase rejects duplicates', async () => {
  const apply = vi.fn(() => {
    throw new Error('Duplicate batch')
  })
  await preview(apply)
  fireEvent.change(screen.getByLabelText('Catalogue medicine (row 1)'), { target: { value: 'a' } })
  fireEvent.click(screen.getByLabelText(/I checked this row/))
  fireEvent.click(screen.getByLabelText(/I checked all selected rows/))
  fireEvent.change(screen.getByLabelText('Batch number (row 1)'), { target: { value: 'B002' } })
  expect(screen.getByRole('button', { name: 'Add reviewed rows to purchase' })).toBeDisabled()
  fireEvent.click(screen.getByLabelText(/I checked this row/))
  fireEvent.click(screen.getByLabelText(/I checked all selected rows/))
  fireEvent.click(screen.getByRole('button', { name: 'Add reviewed rows to purchase' }))
  expect(screen.getByRole('alert')).toHaveTextContent('Duplicate batch')
  expect(screen.getByLabelText('Batch number (row 1)')).toHaveValue('B002')
})
it('reports an unreadable file without applying rows', async () => {
  vi.mocked(readWorkbook).mockRejectedValue(new Error('Unsupported workbook'))
  const apply = vi.fn()
  render(<ExcelInvoiceImport medicines={medicines} onApply={apply} disabled={false} />)
  fireEvent.change(screen.getByLabelText(/Supplier Excel file/), { target: { files: [file] } })
  expect(await screen.findByRole('alert')).toHaveTextContent('Unsupported workbook')
  expect(apply).not.toHaveBeenCalled()
})
