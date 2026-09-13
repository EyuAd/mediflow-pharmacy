import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { Purchasing } from './Purchasing'
import { StockView } from './StockView'

describe('Inventory views', () => {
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
})
