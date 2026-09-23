import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { Dispensing } from './Dispensing'

const medicine = {
  id: 'medicine-1',
  categoryId: 'category-1',
  categoryName: 'Pain relief',
  name: 'Paracetamol',
  genericName: null,
  strength: '500 mg',
  dosageForm: 'Tablet',
  sellingUnit: 'Tablet',
  requiresPrescription: false,
  reorderLevel: 5,
  barcode: '8901234567890',
  isActive: true,
}

describe('Dispensing barcode scanner', () => {
  afterEach(cleanup)

  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string) =>
        Promise.resolve({
          ok: true,
          status: 200,
          json: async () => (input.includes('/catalogue/medicines') ? [medicine] : []),
        }),
      ),
    )
  })

  it('adds a scanned medicine and increments it when scanned again', async () => {
    render(<Dispensing />)
    const scanner = await screen.findByPlaceholderText('Scan barcode and press Enter')

    fireEvent.change(scanner, { target: { value: '8901234567890' } })
    fireEvent.submit(scanner.closest('form')!)
    expect(await screen.findByText('Paracetamol added to the sale.')).toBeInTheDocument()

    const medicineSelect = screen.getByLabelText('Medicine') as HTMLSelectElement
    expect(medicineSelect.value).toBe('medicine-1')
    expect(screen.getByLabelText('Quantity')).toHaveValue(1)

    fireEvent.change(scanner, { target: { value: '8901234567890' } })
    fireEvent.submit(scanner.closest('form')!)
    await waitFor(() => expect(screen.getByLabelText('Quantity')).toHaveValue(2))
  })

  it('shows a useful message for an unknown barcode', async () => {
    render(<Dispensing />)
    const scanner = await screen.findByPlaceholderText('Scan barcode and press Enter')
    fireEvent.change(scanner, { target: { value: 'UNKNOWN-123' } })
    fireEvent.submit(scanner.closest('form')!)

    expect(await screen.findByRole('alert')).toHaveTextContent('not assigned to an active medicine')
  })
})
