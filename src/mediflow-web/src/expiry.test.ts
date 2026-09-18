import { describe, expect, it } from 'vitest'
import { expiryStatus } from './expiry'

describe('expiry priority', () => {
  const reference = new Date(2026, 8, 19, 12)

  it.each([
    ['2026-09-18', 'expired', -1],
    ['2026-09-19', 'critical', 0],
    ['2026-10-19', 'critical', 30],
    ['2026-10-20', 'high', 31],
    ['2026-11-18', 'high', 60],
    ['2026-11-19', 'watch', 61],
    ['2026-12-18', 'watch', 90],
    ['2026-12-19', 'normal', 91],
  ] as const)('classifies %s as %s', (expiryDate, priority, daysRemaining) => {
    expect(expiryStatus(expiryDate, reference)).toMatchObject({ priority, daysRemaining })
  })
})
