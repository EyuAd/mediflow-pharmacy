import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import App from './App'

describe('App', () => {
  it('identifies the product and offline deployment model', () => {
    render(<App />)

    expect(
      screen.getByRole('heading', { name: 'MediFlow Pharmacy' }),
    ).toBeInTheDocument()
    expect(screen.getByText('Internet not required')).toBeInTheDocument()
  })
})

