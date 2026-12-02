import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import App from './App'

describe('App', () => {
  afterEach(cleanup)
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: false, status: 401, json: async () => ({}) }),
    )
  })

  it('shows individual employee sign in when there is no session', async () => {
    render(<App />)

    expect(await screen.findByRole('heading', { name: 'Sign in to continue' })).toBeInTheDocument()
    expect(screen.getByLabelText('Username')).toBeInTheDocument()
    expect(screen.getByLabelText('Password')).toBeInTheDocument()
    expect(screen.getAllByText('Pharmacy Management System')).toHaveLength(1)
  })

  it('lets a pharmacist open dispensing and payments without switching accounts', async () => {
    const user = {
      id: 'pharmacist-1',
      username: 'pharmacist',
      fullName: 'Pharmacist Employee',
      role: 'Pharmacist',
      permissions: [
        'stock.view',
        'patients.manage',
        'prescriptions.manage',
        'sales.prepare',
        'sales.submit',
        'prescriptions.override_warning',
        'payments.receive',
        'returns.execute',
      ],
    }
    vi.mocked(fetch).mockImplementation(
      async (input) =>
        ({
          ok: true,
          status: 200,
          json: async () => (String(input).endsWith('/auth/me') ? user : []),
        }) as Response,
    )
    render(<App />)
    const nav = within(await screen.findByRole('navigation', { name: 'Main navigation' }))
    for (const name of ['Dispensing', 'Cashier queue', 'Customer credit', 'Returns']) {
      expect(nav.getByRole('button', { name })).toBeInTheDocument()
    }
    for (const name of ['Reports', 'Users', 'Purchases', 'Audit log', 'Backup & recovery']) {
      expect(nav.queryByRole('button', { name })).not.toBeInTheDocument()
    }
    fireEvent.click(nav.getByRole('button', { name: 'Dispensing' }))
    expect(await screen.findByRole('heading', { name: 'Prepare a sale' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Prepare for payment' })).toBeInTheDocument()
    fireEvent.click(nav.getByRole('button', { name: 'Cashier queue' }))
    expect(await screen.findByRole('heading', { name: 'Cashier queue' })).toBeInTheDocument()
    expect(screen.getByText('Pharmacist Employee')).toBeInTheDocument()
    expect(fetch).not.toHaveBeenCalledWith('/api/auth/logout', expect.anything())
  })
})
