import { expect, it } from 'vitest'
import { paymentReference } from './paymentReference'

it('creates unique UUID v4 payment references for LAN workstations', () => {
  const first = paymentReference()
  expect(first).toMatch(/^[a-f0-9]{8}-[a-f0-9]{4}-4[a-f0-9]{3}-[89ab][a-f0-9]{3}-[a-f0-9]{12}$/)
  expect(paymentReference()).not.toBe(first)
})
