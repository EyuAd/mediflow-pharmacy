import { fireEvent, render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { FinancialReports } from './FinancialReports'
import { downloadCsv } from './csv'
vi.mock('./csv', () => ({ downloadCsv: vi.fn() }))

describe('Financial reports', () => {
  beforeEach(() =>
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValueOnce({
          ok: true,
          status: 200,
          json: async () => ({
            from: '2026-09-13',
            to: '2026-09-13',
            currency: 'ETB',
            saleCount: 2,
            grossSalesMinor: 10000,
            returnsMinor: 1000,
            netRevenueMinor: 9000,
            cashCollectedMinor: 8000,
            outstandingCreditMinor: 1000,
            estimatedCostMinor: 5000,
            estimatedGrossProfitMinor: 4000,
            paymentMethods: [],
            dailyTotals: [],
            sales: [],
            returns: [],
            productKinds: [
              {
                productKind: 'Medicine',
                grossSalesMinor: 6000,
                returnsMinor: 0,
                netRevenueMinor: 6000,
              },
              {
                productKind: 'Cosmetic',
                grossSalesMinor: 4000,
                returnsMinor: 1000,
                netRevenueMinor: 3000,
              },
            ],
          }),
        })
        .mockResolvedValueOnce({
          ok: true,
          status: 200,
          json: async () => ({
            generatedAtUtc: '2026-09-13T10:00:00Z',
            currency: 'ETB',
            medicineCount: 1,
            batchCount: 1,
            totalUnitsOnHand: 10,
            inventoryCostMinor: 5000,
            potentialRetailMinor: 8000,
            potentialMarginMinor: 3000,
            expiredCostMinor: 0,
            lowStockItems: [],
            expiryRiskItems: [],
          }),
        }),
    ),
  )

  it('shows reconciled administrator metrics', async () => {
    render(<FinancialReports />)

    expect(await screen.findByText('90.00 ETB')).toBeInTheDocument()
    expect(screen.getAllByText('Gross sales').length).toBeGreaterThan(0)
    expect(screen.getByText('Estimated gross profit')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Print report' })).toBeEnabled()
    expect(screen.getByRole('button', { name: 'Download CSV' })).toBeEnabled()
    expect(screen.getByLabelText('CSV report')).toHaveValue('financial-summary')
    expect(screen.getByText('Revenue by product section')).toBeInTheDocument()
    expect(screen.getByText('Cosmetics')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('CSV report'), { target: { value: 'product-sections' } })
    fireEvent.click(screen.getByRole('button', { name: 'Download CSV' }))
    expect(downloadCsv).toHaveBeenCalledWith(expect.any(String), expect.any(Array), [
      ['Medicines', '60.00', '0.00', '60.00'],
      ['Cosmetics', '40.00', '10.00', '30.00'],
    ])
  })
})
