import { cleanup, render, screen } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { ServerStatus } from './ServerStatus'

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

it('reports a working local server without claiming internet connectivity', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: true }))
  render(<ServerStatus />)
  expect(await screen.findByRole('status')).toHaveTextContent('Server connected')
})

it('reports a disconnected server', async () => {
  vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))
  render(<ServerStatus />)
  expect(await screen.findByText('Server unavailable')).toBeInTheDocument()
  expect(screen.getByRole('status')).toHaveAttribute('data-state', 'unavailable')
})
