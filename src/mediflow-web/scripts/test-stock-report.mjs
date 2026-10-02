import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { chromium } from '@playwright/test'

const root = fileURLToPath(new URL('../', import.meta.url))
const origin = 'http://127.0.0.1:5196'
const server = spawn(
  process.execPath,
  ['node_modules/vite/bin/vite.js', '--host', '127.0.0.1', '--port', '5196', '--strictPort'],
  { cwd: root, stdio: 'ignore' },
)
const rows = Array.from({ length: 70 }, (_, index) => ({
  batchId: `batch-${index}`,
  productId: `product-${index}`,
  productName: `Test product ${String(index + 1).padStart(3, '0')}`,
  productKind: index % 2 ? 'Cosmetic' : 'Medicine',
  strength: index % 2 ? null : '500 mg',
  sellingUnit: index % 2 ? 'bottle' : 'tablet',
  batchNumber: `00${index + 1}`,
  expiryDate: '2028-10-31',
  quantityOnHand: 10,
  reservedQuantity: 2,
  availableQuantity: 8,
  unitCostMinor: 1500,
  sellingPriceMinor: 2000,
  stockValueMinor: 15000,
  retailValueMinor: 20000,
  isExpired: false,
  isActive: true,
}))
let browser
try {
  let ready = false
  for (let i = 0; i < 60; i++) {
    if (server.exitCode !== null) throw new Error('Stock browser test server stopped')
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
  await context.route('**/*', (route) => {
    const url = new URL(route.request().url())
    if (url.origin !== origin) {
      external.push(url.href)
      return route.abort()
    }
    if (!url.pathname.startsWith('/api/')) return route.continue()
    if (url.pathname.startsWith('/api/reports/') && url.pathname !== '/api/reports/stock')
      return route.fulfill({
        status: 503,
        contentType: 'application/json',
        body: '{"message":"Not used in this isolated stock-print test."}',
      })
    let data = {}
    if (url.pathname === '/api/auth/me')
      data = {
        id: 'admin',
        username: 'admin',
        fullName: 'Test Administrator',
        role: 'Admin',
        permissions: ['reports.financial.view'],
      }
    if (url.pathname === '/api/reports/stock')
      data = { generatedAtUtc: '2026-10-01T09:00:00Z', currency: 'ETB', rows }
    // Switching to the stock tab promptly cancels the irrelevant summary view.
    return route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(data),
    })
  })
  const page = await context.newPage()
  await page.goto(origin)
  await page.locator('.wordmark img').waitFor()
  assert(
    await page
      .locator('.wordmark img')
      .evaluate((image) => image.complete && image.naturalWidth > 0),
  )
  await page.locator('.wordmark').screenshot({
    path: fileURLToPath(new URL('../../../artifacts/mediflow-pharmacy-mark.png', import.meta.url)),
  })
  await page.getByRole('button', { name: 'Reports', exact: true }).click()
  await page.getByRole('button', { name: 'Current stock', exact: true }).click()
  await page.getByRole('cell', { name: /Test product 070/ }).waitFor()
  assert.equal(await page.locator('tbody tr').count(), 70)
  const downloadPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Download CSV', exact: true }).click()
  const download = await downloadPromise
  await download.saveAs(
    fileURLToPath(new URL('../../../artifacts/stock-report-browser.csv', import.meta.url)),
  )
  await page.emulateMedia({ media: 'print' })
  assert.equal(await page.locator('.no-print:visible').count(), 0)
  await page.pdf({
    path: fileURLToPath(new URL('../../../artifacts/stock-report-browser.pdf', import.meta.url)),
    preferCSSPageSize: true,
    printBackground: true,
  })
  await page.screenshot({
    path: fileURLToPath(new URL('../../../artifacts/stock-report-print.png', import.meta.url)),
    fullPage: true,
  })
  await page.emulateMedia({ media: 'screen' })
  await page.getByRole('combobox', { name: /Product section/ }).selectOption('Cosmetic')
  assert.equal(await page.locator('tbody tr').count(), 35)
  await page.getByLabel('Search products or batches', { exact: true }).fill('Test product 070')
  assert.equal(await page.locator('tbody tr').count(), 1)
  assert.equal(external.length, 0)
  console.log(
    'PASS: 70-row stock report, CSV download, hidden print controls, print-to-PDF, cosmetics/name filters; no external traffic.',
  )
} finally {
  await browser?.close()
  server.kill()
}
