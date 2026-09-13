import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { Returns } from './Returns'

describe('Returns', () => {
  beforeEach(() =>
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }),
    ),
  )

  it('separates administrator approval from cashier execution', async () => {
    render(<Returns canApprove canExecute />)

    expect(screen.getByRole('heading', { name: 'Approve a return' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Approved refunds' })).toBeInTheDocument()
    expect(
      await screen.findByText('No approved returns are awaiting a refund.'),
    ).toBeInTheDocument()
  })
})
