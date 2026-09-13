import { describe, expect, it } from 'vitest'
import { toCsv } from './csv'

describe('CSV export', () => {
  it('escapes quotes, commas and spreadsheet formulas', () => {
    const csv = toCsv(
      ['Name', 'Reason', 'Quantity'],
      [
        ['Aspirin, tablets', 'Patient said "return"', 2],
        ['Unsafe', '=HYPERLINK("bad")', -1],
      ],
    )

    expect(csv).toContain('"Aspirin, tablets","Patient said ""return""",2')
    expect(csv).toContain('"Unsafe","\'=HYPERLINK(""bad"")",-1')
  })
})
