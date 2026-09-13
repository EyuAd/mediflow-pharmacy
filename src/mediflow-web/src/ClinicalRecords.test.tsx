import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ClinicalRecords } from './ClinicalRecords'

describe('ClinicalRecords', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({ ok: true, status: 200, json: async () => [] }),
    )
  })

  it('shows optional patient and prescription controls', () => {
    render(<ClinicalRecords />)

    expect(screen.getByRole('heading', { name: 'Add a patient (optional)' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Record a prescription' })).toBeInTheDocument()
    expect(screen.getByText('Sensitive information')).toBeInTheDocument()
  })
})
