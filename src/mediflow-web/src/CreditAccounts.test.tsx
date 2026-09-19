import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { CreditAccounts } from './CreditAccounts'

describe('Customer credit', () => {
  afterEach(() => {
    cleanup()
    vi.unstubAllGlobals()
  })
  it('records a partial repayment and shows a printable receipt', async () => {
    const account = {
      saleId: 'sale-1',
      receiptNumber: 'MF-1',
      customerName: 'Test Customer',
      creditMinor: 10000,
      repaidMinor: 0,
      creditRefundedMinor: 0,
      outstandingMinor: 10000,
      currency: 'ETB',
    }
    const fetchMock = vi.fn(async (url: string, options?: RequestInit) => {
      const data =
        options?.method === 'POST'
          ? {
              id: 'repayment-1',
              saleId: 'sale-1',
              saleReceiptNumber: 'MF-1',
              customerName: 'Test Customer',
              amountMinor: 2500,
              method: 'Cash',
              currency: 'ETB',
              reference: null,
              cashierName: 'Cashier',
              receivedAtUtc: '2026-09-19T12:00:00Z',
            }
          : url === '/api/credit'
            ? [account]
            : []
      return new Response(JSON.stringify(data))
    })
    vi.stubGlobal('fetch', fetchMock)
    render(<CreditAccounts />)
    fireEvent.click(
      await screen.findByRole('button', { name: 'Receive repayment' }, { timeout: 5000 }),
    )
    fireEvent.change(screen.getByLabelText('Amount (ETB)'), { target: { value: '25.00' } })
    fireEvent.click(screen.getByRole('button', { name: 'Confirm repayment' }))
    expect(
      await screen.findByRole('button', { name: 'Print repayment receipt' }),
    ).toBeInTheDocument()
    await waitFor(() =>
      expect(fetchMock).toHaveBeenCalledWith(
        '/api/credit/sale-1/repayments',
        expect.objectContaining({
          method: 'POST',
          body: expect.stringContaining('"amountMinor":2500'),
        }),
      ),
    )
  })
})
