import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { Catalogue } from './Catalogue'

describe('Catalogue', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }),
    )
  })

  it('lets staff search without showing administrator controls', async () => {
    render(<Catalogue canManage={false} />)

    expect(await screen.findByText('No medicines found.')).toBeInTheDocument()
    expect(screen.getByPlaceholderText('Search by brand or generic name')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Add medicine' })).not.toBeInTheDocument()
  })

  it('shows catalogue creation controls to administrators', () => {
    render(<Catalogue canManage />)

    expect(screen.getByRole('heading', { name: 'Add category' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Add medicine' })).toBeInTheDocument()
  })
})
