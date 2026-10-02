import readExcelFile from 'read-excel-file/web-worker'
import { validateSheets, type ExcelSheet } from './excelImport'

self.onmessage = async (event: MessageEvent<File>) => {
  try {
    const sheets = await readExcelFile(await event.data.arrayBuffer(), {
      trim: false,
      parseNumber: (numericText) => ({ numericText }),
    })
    // The library declaration uses DateConstructor for cells; actual values are Date instances.
    self.postMessage({ sheets: validateSheets(sheets as unknown as ExcelSheet[]) })
  } catch {
    self.postMessage({
      error:
        'Could not read this workbook. Use an unprotected .xlsx file with at most 20 sheets, 2,000 rows per sheet, and 64 columns. Recalculate and save it in Excel first.',
    })
  }
}
