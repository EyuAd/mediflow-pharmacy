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
          json: async () =>
            input.includes('/catalogue/medicines')
              ? [medicine]
              : input.includes('/stock/batches')
                ? [
                    {
                      batchId: 'batch-1',
                      medicineId: medicine.id,
                      medicineName: medicine.name,
                      strength: medicine.strength,
                      batchNumber: 'LOT-ABC-123',
                      expiryDate: '2030-01-01',
                      quantityOnHand: 10,
                      sellingPriceMinor: 500,
                      currency: 'ETB',
                      isExpired: false,
                      expiresSoon: false,
                    },
                  ]
                : [],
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

    const medicineSelect = screen.getByLabelText('Product') as HTMLSelectElement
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

    expect(await screen.findByRole('alert')).toHaveTextContent('not assigned to an active product')
  })

  it('offers payment only after the sale has been submitted successfully', async () => {
    const onOpenPayments = vi.fn()
    const fetchMock = vi.mocked(fetch)
    const defaultFetch = fetchMock.getMockImplementation()!
    fetchMock.mockImplementation((input, init) => {
      if (init?.method === 'POST') {
        return Promise.resolve({
          ok: true,
          status: 200,
          json: async () => ({ id: 'sale-1', totalMinor: 500, currency: 'ETB' }),
        } as Response)
      }
      return defaultFetch(input, init)
    })
    render(<Dispensing onOpenPayments={onOpenPayments} />)
    await screen.findByRole('option', { name: 'Paracetamol 500 mg' })
    expect(screen.queryByRole('button', { name: 'Continue to payment' })).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Product'), { target: { value: medicine.id } })
    fireEvent.submit(screen.getByRole('button', { name: 'Prepare for payment' }).closest('form')!)

    expect(await screen.findByRole('status')).toHaveTextContent('Sale ready for payment')
    expect(onOpenPayments).not.toHaveBeenCalled()
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/sales/sale-1/submit',
      expect.objectContaining({ method: 'POST' }),
    )
    fireEvent.click(screen.getByRole('button', { name: 'Continue to payment' }))
    expect(onOpenPayments).toHaveBeenCalledOnce()
  })

  it('does not offer payment when stock reservation fails', async () => {
    const onOpenPayments = vi.fn()
    const fetchMock = vi.mocked(fetch)
    const defaultFetch = fetchMock.getMockImplementation()!
    fetchMock.mockImplementation((input, init) => {
      if (init?.method === 'POST') {
        return Promise.resolve({
          ok: !String(input).endsWith('/submit'),
          status: String(input).endsWith('/submit') ? 409 : 200,
          json: async () =>
            String(input).endsWith('/submit')
              ? { detail: 'Insufficient stock.' }
              : { id: 'sale-1' },
        } as Response)
      }
      return defaultFetch(input, init)
    })
    render(<Dispensing onOpenPayments={onOpenPayments} />)
    await screen.findByRole('option', { name: 'Paracetamol 500 mg' })
    fireEvent.change(screen.getByLabelText('Product'), { target: { value: medicine.id } })
    fireEvent.submit(screen.getByRole('button', { name: 'Prepare for payment' }).closest('form')!)

    expect(await screen.findByRole('alert')).toHaveTextContent('Insufficient stock.')
    expect(screen.queryByRole('button', { name: 'Continue to payment' })).not.toBeInTheDocument()
    expect(onOpenPayments).not.toHaveBeenCalled()
  })

  it('finds a medicine by partial name and batch number, then adds to the same sale line', async () => {
    render(<Dispensing />)
    const search = screen.getByLabelText('Search by product name or batch number')
    fireEvent.change(search, { target: { value: '  parac  ' } })
    const add = await screen.findByRole('button', { name: 'Add Paracetamol 500 mg to sale' })
    expect(screen.getByText('Batch LOT-ABC-123')).toBeInTheDocument()
    fireEvent.click(add)
    expect(screen.getByLabelText('Product')).toHaveValue(medicine.id)
    fireEvent.change(search, { target: { value: 'abc-123' } })
    fireEvent.click(screen.getByRole('button', { name: 'Add Paracetamol 500 mg to sale' }))
    expect(screen.getByLabelText('Quantity')).toHaveValue(2)
    fireEvent.change(search, { target: { value: 'missing-batch' } })
    expect(screen.getByText('No matching products or batches found.')).toBeInTheDocument()
  })
})
