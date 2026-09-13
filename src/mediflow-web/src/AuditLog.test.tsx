import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AuditLog } from './AuditLog'

describe('Audit log', () => {
  beforeEach(() =>
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }),
    ),
  )

  it('shows protected history filters and empty state', async () => {
    render(<AuditLog />)

    expect(screen.getByPlaceholderText('Action, person, entity or reason')).toBeInTheDocument()
    expect(await screen.findByText('No audit events match these filters.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Download CSV' })).toBeEnabled()
  })
})
