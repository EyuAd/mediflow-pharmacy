import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { BackupManagement } from './BackupManagement'

const backup = {
  id: 'mediflow_1',
  fileName: 'mediflow_1.dump',
  sizeBytes: 2048,
  sha256: 'a'.repeat(64),
  createdAtUtc: '2026-09-13T12:00:00Z',
  lastVerifiedAtUtc: null,
  integrityVerified: false,
}

describe('BackupManagement', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('creates and verifies a backup', async () => {
    const fetchMock = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            enabled: true,
            hourInEthiopia: 20,
            lastSuccessUtc: null,
            nextAttemptUtc: null,
            error: null,
            running: false,
          }),
        ),
      )
      .mockResolvedValueOnce(
        new Response(JSON.stringify([]), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        }),
      )
      .mockResolvedValueOnce(
        new Response(JSON.stringify(backup), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        }),
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            ...backup,
            lastVerifiedAtUtc: '2026-09-13T12:01:00Z',
            integrityVerified: true,
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } },
        ),
      )
    render(<BackupManagement />)
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
    expect(await screen.findByText(/Enabled · every day at 20:00/)).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Create backup now' }))
    expect(await screen.findByText('mediflow_1.dump')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Verify' }))
    expect(await screen.findByText('Verified')).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/backups',
      expect.objectContaining({ method: 'POST' }),
    )
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/backups/mediflow_1/verify',
      expect.objectContaining({ method: 'POST' }),
    )
  })
})
