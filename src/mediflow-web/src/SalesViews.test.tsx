import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { CashierQueue } from './CashierQueue'
import { Dispensing } from './Dispensing'

describe('Sales handoff views', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }))
  })

  it('shows the pharmacist sale form', () => {
    render(<Dispensing />)

    expect(screen.getByRole('heading', { name: 'Prepare a sale' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Send to cashier' })).toBeInTheDocument()
  })

  it('shows an empty cashier queue', async () => {
    render(<CashierQueue />)

    expect(await screen.findByRole('heading', { name: 'No customers waiting' })).toBeInTheDocument()
  })
})
