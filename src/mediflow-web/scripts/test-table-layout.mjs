import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { chromium } from '@playwright/test'

const root = fileURLToPath(new URL('../', import.meta.url))
const installed = process.argv.includes('--installed')
const origin = installed ? 'https://localhost:5080' : 'http://127.0.0.1:5197'
const server = installed
  ? null
  : spawn(
      process.execPath,
      ['node_modules/vite/bin/vite.js', '--host', '127.0.0.1', '--port', '5197', '--strictPort'],
      { cwd: root, stdio: 'ignore' },
    )
const backup = {
  id: 'layout-test',
  fileName: 'mediflow_20260930_190735_798Z_760435589d034a02955b4fb95e61fb57.dump',
  sizeBytes: 91648,
  sha256: '68b39f68cd10'.repeat(5) + 'abcd',
  createdAtUtc: '2026-09-30T19:07:35Z',
  lastVerifiedAtUtc: '2026-09-30T19:07:36Z',
  integrityVerified: true,
}
const products = ['Medicine', 'Cosmetic'].flatMap((productKind) =>
  [true, false].map((isActive, index) => ({
    id: `${productKind}-${index}`,
    productKind,
    name: productKind === 'Medicine' ? 'Test - Amoxicillin' : 'Test - Body lotion',
    genericName: 'Amoxicillin',
    strength: '500 mg',
    categoryId: 'category',
    categoryName: 'Prescription medicines and related products',
    dosageForm: productKind === 'Medicine' ? 'Capsule' : 'Lotion',
    sellingUnit: productKind === 'Medicine' ? 'capsule' : 'bottle',
    barcode: index ? '123456789012345678901234567890' : null,
    requiresPrescription: productKind === 'Medicine',
    reorderLevel: 20,
    isActive,
  })),
)
let browser
try {
  let ready = installed
  for (let attempt = 0; attempt < 60 && !ready; attempt++) {
    if (server.exitCode !== null) throw new Error('Table-layout test server stopped')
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
    timezoneId: 'Africa/Nairobi',
  })
  const external = []
  const errors = []
  await context.route('**/*', (route) => {
    const url = new URL(route.request().url())
    if (url.origin !== origin) {
      external.push(url.href)
      return route.abort()
    }
    if (!url.pathname.startsWith('/api/')) return route.continue()
    let data = []
    if (url.pathname === '/api/auth/me')
      data = {
        id: 'test-admin',
        username: 'test-admin',
        fullName: 'Layout Test',
        role: 'Admin',
        permissions: ['stock.view', 'catalogue.manage', 'backup.create'],
      }
    if (url.pathname === '/api/catalogue/medicines') data = products
    if (url.pathname === '/api/catalogue/categories')
      data = [{ id: 'category', name: 'Test category', isActive: true }]
    if (url.pathname === '/api/backups')
      data = [
        backup,
        { ...backup, id: 'unverified', integrityVerified: false, lastVerifiedAtUtc: null },
      ]
    if (url.pathname === '/api/backups/schedule')
      data = { enabled: true, hourInEthiopia: 20, running: false }
    if (url.pathname.endsWith('/verify')) data = backup
    return route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(data),
    })
  })
  const page = await context.newPage()
  page.on('pageerror', (error) => errors.push(error.message))
  await page.goto(origin)
  for (const width of [1920, 1592, 1366, 1024, 768, 390]) {
    await page.setViewportSize({ width, height: 900 })
    for (const section of ['Medicines', 'Cosmetics', 'Backup & recovery']) {
      await page.getByRole('button', { name: section, exact: true }).click()
      const table = page.locator(
        section.startsWith('Backup') ? '.backup-table' : '.catalogue-table',
      )
      await table.locator('tbody tr').first().waitFor()
      const results = await table.evaluate((element) => {
        const targets = [
          ...element.querySelectorAll(
            '.text-button, .pill, .backup-checksum, .backup-size, .backup-timestamp span',
          ),
        ]
        return targets.map((target) => {
          const range = document.createRange()
          range.selectNodeContents(target)
          return {
            text: target.textContent,
            lines: new Set(
              [...range.getClientRects()].map((rectangle) => Math.round(rectangle.top)),
            ).size,
            clipped: target.scrollWidth > target.clientWidth + 1,
          }
        })
      })
      for (const result of results) {
        assert.equal(result.lines, 1, `${section} at ${width}px wrapped ${result.text}`)
        assert.equal(result.clipped, false, `${section} at ${width}px clipped ${result.text}`)
      }
      assert(
        await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1),
        `${section} at ${width}px overflowed the page`,
      )
      const wrapper = table.locator('..')
      // On narrow windows, the table scrolls inside its own card, not the entire page.
      await wrapper.evaluate((element) => {
        element.scrollLeft = element.scrollWidth
      })
      await table
        .getByRole('button', {
          name: section.startsWith('Backup') ? 'Verify' : 'Deactivate',
          exact: true,
        })
        .first()
        .scrollIntoViewIfNeeded()
      if (width === 1366 || width === 1920 || width === 390) {
        await wrapper.screenshot({
          path: fileURLToPath(
            new URL(
              `../../../artifacts/layout-${section.split(' ')[0].toLowerCase()}-${width}.png`,
              import.meta.url,
            ),
          ),
        })
      }
      if (section.startsWith('Backup')) {
        assert.equal(
          await table.locator('.backup-checksum').first().getAttribute('title'),
          backup.sha256,
        )
        assert.equal(
          await table.locator('.backup-file-name').first().textContent(),
          backup.fileName,
        )
      }
    }
  }
  assert.equal(external.length, 0)
  assert.deepEqual(errors, [])
  console.log(
    'PASS: medicines, cosmetics and backup tables at six widths (390–1920px); single-line actions/badges/checksums, preserved filenames, internal scrolling, no page overflow or external requests.',
  )
} finally {
  await browser?.close()
  server?.kill()
}
