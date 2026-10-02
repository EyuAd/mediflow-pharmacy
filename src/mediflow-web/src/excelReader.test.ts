import { expect, it } from 'vitest'
import { readWorkbook } from './excelReader'

it('rejects images, legacy and macro-enabled files before creating a worker', async () => {
  for (const name of ['invoice.png', 'invoice.xls', 'invoice.xlsm']) {
    await expect(
      readWorkbook(new File(['test'], name), new AbortController().signal),
    ).rejects.toThrow('.xlsx')
  }
})
it('rejects empty and oversized workbooks before reading', async () => {
  for (const file of [
    new File([], 'empty.xlsx'),
    new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'large.xlsx'),
  ]) {
    await expect(readWorkbook(file, new AbortController().signal)).rejects.toThrow('5 MB')
  }
})
it('does not start a cancelled read', async () => {
  const abort = new AbortController()
  abort.abort()
  await expect(readWorkbook(new File(['data'], 'invoice.xlsx'), abort.signal)).rejects.toThrow(
    'cancelled',
  )
})
