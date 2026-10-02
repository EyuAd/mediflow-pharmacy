import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { chromium } from '@playwright/test'

const root = fileURLToPath(new URL('../', import.meta.url))
const origin = 'http://127.0.0.1:5197'
const server = spawn(
  process.execPath,
  ['node_modules/vite/bin/vite.js', '--host', '127.0.0.1', '--port', '5197', '--strictPort'],
  { cwd: root, stdio: 'ignore' },
)
let browser
try {
  let ready = false
  for (let i = 0; i < 60; i++) {
    if (server.exitCode !== null) throw Error('Test server stopped')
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
    viewport: { width: 1366, height: 900 },
    serviceWorkers: 'block',
  })
  const writes = []
  await context.route('**/*', (route) => {
    const req = route.request(),
      url = new URL(req.url())
    if (url.origin !== origin) return route.abort()
    if (!url.pathname.startsWith('/api/')) return route.continue()
    if (req.method() !== 'GET') {
      writes.push(req.url())
      return route.fulfill({ status: 500, body: '{}' })
    }
    let data = []
    if (url.pathname === '/api/auth/me')
      data = {
        id: 'test',
        username: 'test',
        fullName: 'Test Admin',
        role: 'Admin',
        permissions: ['stock.view', 'catalogue.manage', 'sales.prepare'],
      }
    else if (url.pathname.includes('categories'))
      data = [{ id: 'cat', name: 'Skin care', isActive: true }]
    else if (url.pathname.includes('medicines'))
      data = [
        {
          id: 'cos',
          categoryId: 'cat',
          categoryName: 'Skin care',
          name: 'Body lotion',
          productKind: 'Cosmetic',
          brand: 'Example',
          size: '200 ml',
          shade: 'Natural',
          dosageForm: 'Lotion',
          sellingUnit: 'Bottle',
          requiresPrescription: false,
          isActive: true,
          reorderLevel: 2,
          barcode: '12345678',
        },
      ]
    return route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(data),
    })
  })
  const page = await context.newPage()
  const errors = []
  page.on('pageerror', (error) => errors.push(error.message))
  await page.goto(origin)
  await page.getByRole('button', { name: 'Cosmetics', exact: true }).click()
  await page.getByRole('heading', { name: 'Cosmetics catalogue' }).waitFor()
  await page.getByText('Body lotion', { exact: true }).waitFor()
  assert.equal(await page.getByLabel('Requires prescription').count(), 0)
  await page.screenshot({
    path: fileURLToPath(new URL('../../../artifacts/cosmetics-catalogue.png', import.meta.url)),
    fullPage: true,
  })
  await page.getByRole('button', { name: 'Dispensing', exact: true }).click()
  await page.getByLabel('Product section').selectOption('Cosmetic')
  await page.getByLabel('Search by product name or batch number').fill('natural')
  await page.getByRole('button', { name: 'Add Body lotion to sale' }).click()
  assert.equal(await page.getByLabel('Product', { exact: true }).inputValue(), 'cos')
  assert.equal(await page.getByText(/Override required/).count(), 0)
  assert.equal(writes.length, 0)
  assert.equal(errors.length, 0)
  console.log(
    'PASS: cosmetics catalogue, variant search and pharmacist cart; no API writes or page errors.',
  )
} finally {
  await browser?.close()
  server.kill()
}
