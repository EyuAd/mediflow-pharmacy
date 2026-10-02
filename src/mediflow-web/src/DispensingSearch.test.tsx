import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { DispensingSearch } from './DispensingSearch'
import type { MedicineSummary } from './api'

afterEach(cleanup)
it('finds cosmetic variants and sends them to the existing cart callback', () => {
  const product: MedicineSummary = {
    id: 'cos',
    categoryId: 'cat',
    categoryName: 'Skin care',
    name: 'Lotion',
    genericName: null,
    strength: null,
    dosageForm: 'Lotion',
    sellingUnit: 'Bottle',
    requiresPrescription: false,
    reorderLevel: 2,
    barcode: '12345678',
    isActive: true,
    productKind: 'Cosmetic',
    brand: 'Example',
    size: '200 ml',
    shade: 'Natural',
  }
  const add = vi.fn()
  render(<DispensingSearch medicines={[product]} batches={[]} onAdd={add} disabled={false} />)
  fireEvent.change(screen.getByLabelText('Search by product name or batch number'), {
    target: { value: 'natural' },
  })
  fireEvent.change(screen.getByLabelText('Product section'), { target: { value: 'Medicine' } })
  expect(screen.queryByRole('button', { name: 'Add Lotion to sale' })).not.toBeInTheDocument()
  fireEvent.change(screen.getByLabelText('Product section'), { target: { value: 'Cosmetic' } })
  fireEvent.click(screen.getByRole('button', { name: 'Add Lotion to sale' }))
  expect(add).toHaveBeenCalledWith(product)
})
