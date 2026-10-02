import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { chromium } from '@playwright/test'
import { zipSync, strToU8 } from 'fflate'

// Minimal, in-memory OpenXML fixture. No real pharmacy records are used or written.
const entries = {
  '[Content_Types].xml':
    '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>',
  '_rels/.rels':
    '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>',
  'xl/workbook.xml':
    '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Supplier invoice" sheetId="1" r:id="rId1"/></sheets></workbook>',
  'xl/_rels/workbook.xml.rels':
    '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>',
  'xl/styles.xml':
    '<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><cellXfs count="2"><xf numFmtId="0"/><xf numFmtId="14"/></cellXfs></styleSheet>',
}
const textCell = (ref, text) => `<c r="${ref}" t="inlineStr"><is><t>${text}</t></is></c>`
const headers = [
  'Description',
  'Batch',
  'Expiry date',
  'Quantity',
  'Unit cost',
  'Selling price',
  'Unit',
]
entries['xl/worksheets/sheet1.xml'] =
  `<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData><row r="1">${headers.map((text, i) => textCell(`${String.fromCharCode(65 + i)}1`, text)).join('')}</row><row r="2">${textCell('A2', 'Amoxid')}${textCell('B2', '00123')}<c r="C2" s="1"><v>47057</v></c><c r="D2"><v>5</v></c><c r="E2"><v>147.20</v></c><c r="F2"><v>160</v></c>${textCell('G2', 'BOTTLE')}</row></sheetData></worksheet>`
const buffer = Buffer.from(
  zipSync(Object.fromEntries(Object.entries(entries).map(([name, xml]) => [name, strToU8(xml)]))),
)
const root = fileURLToPath(new URL('../', import.meta.url))
const origin = 'http://127.0.0.1:5195'
const server = spawn(
  process.execPath,
  ['node_modules/vite/bin/vite.js', '--host', '127.0.0.1', '--port', '5195', '--strictPort'],
  { cwd: root, stdio: 'ignore' },
)
let browser
try {
  let ready = false
  for (let i = 0; i < 60; i++) {
    if (server.exitCode !== null) throw new Error('Excel test server stopped')
    try {
      ready = (await fetch(origin)).ok
    } catch {
      /* starting */
    }
    if (ready) break
    await new Promise((resolve) => setTimeout(resolve, 500))
  }
  assert(ready)
  browser = await chromium.launch({ channel: 'msedge', headless: true })
  const context = await browser.newContext({
    serviceWorkers: 'block',
    viewport: { width: 1366, height: 900 },
  })
  const external = []
  const writes = []
  const medicine = {
    id: 'med-a',
    name: 'Amoxid',
    strength: '250 mg/5 ml',
    sellingUnit: 'bottle',
    isActive: true,
  }
  await context.route('**/*', (route) => {
    const req = route.request()
    const url = new URL(req.url())
    if (url.origin !== origin) {
      external.push(req.url())
      return route.abort()
    }
    if (url.pathname.startsWith('/api/')) {
      if (req.method() !== 'GET') {
        writes.push(req.url())
        return route.fulfill({ status: 500, body: '{}' })
      }
      let data = []
      if (url.pathname === '/api/auth/me')
        data = {
          id: 'user',
          username: 'test',
          fullName: 'Test User',
          role: 'Admin',
          permissions: ['purchases.manage'],
        }
      else if (url.pathname.includes('medicines')) data = [medicine]
      else if (url.pathname.includes('suppliers'))
        data = [{ id: 'supplier', name: 'Test Supplier' }]
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(data),
      })
    }
    return route.continue()
  })
  const page = await context.newPage()
  await page.goto(origin)
  await page.getByRole('button', { name: 'Purchases', exact: true }).click()
  assert.equal(await page.getByText('Import an invoice photo').count(), 0)
  await page.getByLabel('Supplier Excel file (.xlsx, up to 5 MB)').setInputFiles({
    name: 'supplier.xlsx',
    mimeType: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    buffer,
  })
  await page.getByRole('button', { name: 'Preview import', exact: true }).waitFor()
  await page.getByRole('button', { name: 'Preview import', exact: true }).click()
  const add = page.getByRole('button', { name: 'Add reviewed rows to purchase' })
  assert(await add.isDisabled())
  assert.equal(await page.getByLabel('Batch number (row 1)', { exact: true }).inputValue(), '00123')
  assert.equal(
    await page.getByLabel('Expiry date (row 1)', { exact: true }).inputValue(),
    '2028-10-31',
  )
  assert.equal(
    await page.getByLabel('Cost per selling unit (ETB, row 1)', { exact: true }).inputValue(),
    '147.20',
  )
  await page.screenshot({
    path: fileURLToPath(new URL('../../../artifacts/excel-review.png', import.meta.url)),
    fullPage: true,
  })
  await page.getByLabel('Catalogue medicine (row 1)', { exact: true }).selectOption('med-a')
  await page.getByLabel(/I checked this row/).check()
  await page.getByLabel(/I checked all selected rows/).check()
  await add.click()
  assert.equal(await page.locator('.purchase-line').count(), 1)
  assert.equal(
    await page.locator('.purchase-line').getByLabel('Batch number', { exact: true }).inputValue(),
    '00123',
  )
  assert.equal(writes.length, 0, 'Import must not mutate stock or call any write API')
  assert.equal(external.length, 0, 'Import must work without external requests')
  assert.equal(
    await page.getByText('Invoice reference (required for Excel imports)', { exact: true }).count(),
    1,
  )
  await page.screenshot({
    path: fileURLToPath(new URL('../../../artifacts/excel-import.png', import.meta.url)),
    fullPage: true,
  })
  console.log(
    'PASS: real XLSX upload, local worker, leading-zero batch, Excel date, exact price, manual review, purchase draft; no external traffic or stock writes.',
  )
} finally {
  await browser?.close()
  server.kill()
}
