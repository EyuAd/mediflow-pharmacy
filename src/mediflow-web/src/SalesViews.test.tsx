import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { salesApi } from './api'
import { CashierQueue } from './CashierQueue'
import { Dispensing } from './Dispensing'

describe('Sales handoff views', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }),
    )
  })

  it('shows the pharmacist sale form', () => {
    render(<Dispensing />)

    expect(screen.getByRole('heading', { name: 'Prepare a sale' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Send to cashier' })).toBeInTheDocument()
  })

  it('requires a reason to cancel an unpaid submitted sale', async () => {
    vi.spyOn(salesApi, 'listDrafts')
      .mockResolvedValueOnce([
        {
          id: 'sale-1',
          status: 'Submitted',
          pharmacistUserId: 'user-1',
          pharmacistName: 'Pharmacist',
          patientId: null,
          patientName: null,
          prescriptionId: null,
          createdAtUtc: '2026-09-19T10:00:00Z',
          submittedAtUtc: '2026-09-19T10:01:00Z',
          totalMinor: 1000,
          currency: 'ETB',
          items: [],
        },
      ])
      .mockResolvedValue([])
    const cancel = vi.spyOn(salesApi, 'cancel').mockResolvedValue(undefined)
    render(<Dispensing />)
    const button = await screen.findByRole('button', { name: 'Cancel unpaid sale' })
    expect(button).toBeDisabled()
    fireEvent.change(screen.getByLabelText('Cancellation reason'), {
      target: { value: 'Customer changed their mind' },
    })
    fireEvent.click(button)
    expect(
      await screen.findByText('Unpaid sale cancelled. Reserved stock is available again.'),
    ).toBeInTheDocument()
    expect(cancel).toHaveBeenCalledWith('sale-1', 'Customer changed their mind')
  })

  it('shows an empty cashier queue', async () => {
    render(<CashierQueue />)

    expect(await screen.findByRole('heading', { name: 'No customers waiting' })).toBeInTheDocument()
  })

  it('shows payment controls for a submitted sale', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => [
          {
            id: 'sale-1',
            status: 'Submitted',
            pharmacistUserId: 'user-1',
            pharmacistName: 'Helen',
            patientId: null,
            patientName: null,
            prescriptionId: null,
            createdAtUtc: '2026-09-13T10:00:00Z',
            submittedAtUtc: '2026-09-13T10:01:00Z',
            totalMinor: 2500,
            currency: 'ETB',
            items: [
              {
                id: 'item-1',
                medicineId: 'medicine-1',
                medicineName: 'Amoxicillin',
                quantity: 1,
                lineTotalMinor: 2500,
              },
            ],
          },
        ],
      }),
    )

    render(<CashierQueue />)

    expect(await screen.findByRole('button', { name: 'Complete payment' })).toBeEnabled()
    expect(screen.getByDisplayValue('25.00')).toBeInTheDocument()
  })
})
