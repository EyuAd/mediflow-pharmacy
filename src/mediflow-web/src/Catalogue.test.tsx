import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { Catalogue } from './Catalogue'

describe('Catalogue', () => {
  afterEach(cleanup)
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }),
    )
  })

  it('lets staff search without showing administrator controls', async () => {
    render(<Catalogue canManage={false} />)

    expect(await screen.findByText('No medicines found.')).toBeInTheDocument()
    expect(screen.getByPlaceholderText('Search by name or barcode')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Add medicine' })).not.toBeInTheDocument()
  })

  it('shows catalogue creation controls to administrators', () => {
    render(<Catalogue canManage />)

    expect(screen.getByRole('heading', { name: 'Add category' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Add medicine' })).toBeInTheDocument()
    expect(screen.getByPlaceholderText('Scan the package barcode')).toBeInTheDocument()
  })

  it('creates cosmetics without prescription requirements', async () => {
    const fetcher = vi.fn().mockImplementation((url: string, options?: RequestInit) =>
      Promise.resolve({
        ok: true,
        status: 200,
        json: async () =>
          url.includes('categories')
            ? [{ id: 'category-1', name: 'Skin care', isActive: true }]
            : options?.method === 'POST'
              ? {}
              : [],
      }),
    )
    vi.stubGlobal('fetch', fetcher)
    render(<Catalogue canManage productKind="Cosmetic" />)
    expect(await screen.findByRole('option', { name: 'Skin care' })).toBeInTheDocument()
    expect(screen.queryByLabelText('Requires prescription')).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Cosmetic product name'), {
      target: { value: 'Body lotion' },
    })
    fireEvent.change(screen.getByLabelText('Product form'), { target: { value: 'Lotion' } })
    fireEvent.change(screen.getByLabelText('Selling unit'), { target: { value: 'Bottle' } })
    fireEvent.change(screen.getByLabelText('Brand (optional)'), { target: { value: 'Example' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save cosmetic' }))
    await waitFor(() =>
      expect(fetcher).toHaveBeenCalledWith(
        '/api/catalogue/medicines',
        expect.objectContaining({ method: 'POST' }),
      ),
    )
    const sent = fetcher.mock.calls.find(([, options]) => options?.method === 'POST')![1]
    expect(JSON.parse(sent.body)).toMatchObject({
      productKind: 'Cosmetic',
      requiresPrescription: false,
      brand: 'Example',
      name: 'Body lotion',
    })
  })

  it('keeps the cosmetic catalogue separate from medicines', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((url: string) =>
        Promise.resolve({
          ok: true,
          status: 200,
          json: async () =>
            url.includes('medicines')
              ? [
                  { id: 'med', name: 'Paracetamol', productKind: 'Medicine', isActive: true },
                  { id: 'cos', name: 'Body lotion', productKind: 'Cosmetic', isActive: true },
                ]
              : [],
        }),
      ),
    )
    render(<Catalogue canManage={false} productKind="Cosmetic" />)
    expect(await screen.findByText('Body lotion')).toBeInTheDocument()
    expect(screen.queryByText('Paracetamol')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save cosmetic' })).not.toBeInTheDocument()
  })
})
