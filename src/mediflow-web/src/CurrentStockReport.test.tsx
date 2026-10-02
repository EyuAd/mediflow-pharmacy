import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { CurrentStockReport } from './CurrentStockReport'
import { downloadCsv } from './csv'
vi.mock('./csv', () => ({ downloadCsv: vi.fn() }))
afterEach(() => {
  cleanup()
  vi.restoreAllMocks()
})
const makeRow = (id: string, kind: string, onHand: number) => ({
  batchId: id,
  productId: id,
  productName: kind === 'Cosmetic' ? 'Body lotion' : 'Paracetamol',
  productKind: kind,
  strength: null,
  sellingUnit: 'bottle',
  batchNumber: `00${id}`,
  expiryDate: '2028-01-31',
  quantityOnHand: onHand,
  reservedQuantity: 1,
  availableQuantity: onHand - 1,
  unitCostMinor: 600,
  sellingPriceMinor: 1000,
  stockValueMinor: onHand * 600,
  retailValueMinor: onHand * 1000,
  isExpired: false,
  isActive: true,
})
describe('Current stock report', () => {
  it('filters the printed rows and CSV consistently while preserving batch identifiers', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          generatedAtUtc: '2026-10-01T10:00:00Z',
          currency: 'ETB',
          rows: [
            makeRow('1', 'Medicine', 10),
            makeRow('2', 'Cosmetic', 5),
            makeRow('3', 'Medicine', 0),
          ],
        }),
      }),
    )
    const print = vi.spyOn(window, 'print').mockImplementation(() => {})
    render(<CurrentStockReport />)
    expect(await screen.findByText('Paracetamol')).toBeInTheDocument()
    expect(screen.getByText('Body lotion')).toBeInTheDocument()
    expect(within(screen.getByRole('table')).getAllByRole('row')).toHaveLength(3)
    fireEvent.change(screen.getByLabelText('Product section'), { target: { value: 'Cosmetic' } })
    expect(screen.queryByText('Paracetamol')).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Download CSV' }))
    const call = vi.mocked(downloadCsv).mock.calls.at(-1)!
    expect(call[2]).toHaveLength(1)
    expect(call[2][0]).toContain('002')
    expect(call[2][0]).toContain('30.00')
    fireEvent.click(screen.getByRole('button', { name: 'Print stock report' }))
    expect(print).toHaveBeenCalledOnce()
    fireEvent.change(screen.getByLabelText('Product section'), { target: { value: 'All' } })
    fireEvent.click(screen.getByLabelText('Include zero-stock batches'))
    expect(within(screen.getByRole('table')).getAllByRole('row')).toHaveLength(4)
    fireEvent.change(screen.getByLabelText('Search products or batches'), {
      target: { value: '003' },
    })
    expect(within(screen.getByRole('table')).getAllByRole('row')).toHaveLength(2)
  })
})
