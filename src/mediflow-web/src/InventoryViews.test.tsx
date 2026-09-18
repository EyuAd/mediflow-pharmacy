import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { Purchasing } from './Purchasing'
import { StockView } from './StockView'

describe('Inventory views', () => {
  afterEach(() => {
    cleanup()
    vi.unstubAllGlobals()
  })

  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }),
    )
  })

  it('shows an empty stock state', async () => {
    render(<StockView />)
    expect(await screen.findByText('No stock has been received yet.')).toBeInTheDocument()
  })

  it('shows supplier and purchase receiving controls', () => {
    render(<Purchasing />)
    expect(screen.getByRole('heading', { name: 'Add supplier' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Receive a purchase' })).toBeInTheDocument()
  })

  it('shows adjustment controls only when authorized', () => {
    render(<StockView canAdjust />)

    expect(screen.getByRole('heading', { name: 'Record a stock adjustment' })).toBeInTheDocument()
  })

  it('prioritizes and filters stocked batches by expiry risk', async () => {
    const dateFromToday = (days: number) => {
      const value = new Date()
      value.setDate(value.getDate() + days)
      value.setMinutes(value.getMinutes() - value.getTimezoneOffset())
      return value.toISOString().slice(0, 10)
    }
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => [
          {
            batchId: 'critical-batch',
            medicineId: 'medicine-1',
            medicineName: 'Critical medicine',
            strength: '10 mg',
            batchNumber: 'CR-1',
            expiryDate: dateFromToday(10),
            quantityOnHand: 5,
            sellingPriceMinor: 1000,
            currency: 'ETB',
            isExpired: false,
            expiresSoon: true,
          },
          {
            batchId: 'high-batch',
            medicineId: 'medicine-2',
            medicineName: 'High priority medicine',
            strength: '20 mg',
            batchNumber: 'HI-1',
            expiryDate: dateFromToday(45),
            quantityOnHand: 3,
            sellingPriceMinor: 2000,
            currency: 'ETB',
            isExpired: false,
            expiresSoon: true,
          },
        ],
      }),
    )

    render(<StockView />)

    expect(await screen.findByText('Critical · 10 days left')).toBeInTheDocument()
    expect(screen.getByText('High · 45 days left')).toBeInTheDocument()

    fireEvent.change(screen.getByLabelText('Show'), { target: { value: 'high' } })
    expect(screen.queryByText('Critical medicine')).not.toBeInTheDocument()
    expect(screen.getByText('High priority medicine')).toBeInTheDocument()
  })
})
