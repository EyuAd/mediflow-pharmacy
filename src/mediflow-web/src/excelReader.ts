import type { ExcelSheet } from './excelImport'

export function readWorkbook(file: File, signal: AbortSignal): Promise<ExcelSheet[]> {
  if (!/\.xlsx$/i.test(file.name))
    return Promise.reject(
      new Error(
        'Choose an Excel .xlsx file. Save legacy .xls or macro-enabled files as .xlsx first.',
      ),
    )
  if (file.size === 0 || file.size > 5 * 1024 * 1024)
    return Promise.reject(new Error('Choose a non-empty workbook no larger than 5 MB.'))
  if (signal.aborted) return Promise.reject(new Error('Reading cancelled.'))
  return new Promise((resolve, reject) => {
    const worker = new Worker(new URL('./excelReader.worker.ts', import.meta.url), {
      type: 'module',
    })
    const finish = () => {
      clearTimeout(timeout)
      signal.removeEventListener('abort', abort)
      worker.terminate()
    }
    const abort = () => {
      finish()
      reject(new Error('Reading cancelled.'))
    }
    const timeout = setTimeout(() => {
      finish()
      reject(new Error('Reading took too long. Try a smaller workbook.'))
    }, 30000)
    signal.addEventListener('abort', abort, { once: true })
    worker.onmessage = (event: MessageEvent<{ sheets?: ExcelSheet[]; error?: string }>) => {
      finish()
      if (event.data.sheets) resolve(event.data.sheets)
      else reject(new Error(event.data.error || 'Could not read the workbook.'))
    }
    worker.onerror = () => {
      finish()
      reject(new Error('Could not start the Excel reader. Refresh the application and try again.'))
    }
    worker.postMessage(file)
  })
}
