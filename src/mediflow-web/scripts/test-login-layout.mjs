import assert from 'node:assert/strict'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { chromium } from '@playwright/test'

const root = fileURLToPath(new URL('../', import.meta.url))
const origin = 'http://127.0.0.1:5194'
const server = spawn(
  process.execPath,
  ['node_modules/vite/bin/vite.js', '--host', '127.0.0.1', '--port', '5194', '--strictPort'],
  { cwd: root, stdio: 'ignore' },
)
let browser
try {
  let ready = false
  for (let i = 0; i < 60; i++) {
    if (server.exitCode !== null) throw new Error('Layout test server stopped')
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
  const page = await browser.newPage()
  await page.route('**/api/**', (route) =>
    route.fulfill({ status: 401, contentType: 'application/json', body: '{}' }),
  )
  for (const width of [320, 768, 1024, 1366, 1920]) {
    await page.setViewportSize({ width, height: 900 })
    await page.goto(origin)
    await page.getByRole('button', { name: 'Sign in', exact: true }).waitFor()
    assert.equal(await page.getByText('Pharmacy Management System', { exact: true }).count(), 1)
    assert(
      await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
      `Page overflow at ${width}px`,
    )
    for (const label of ['Username', 'Password']) {
      const box = await page.getByLabel(label, { exact: true }).boundingBox()
      assert(box && box.x >= 0 && box.x + box.width <= width, `${label} clipped at ${width}px`)
    }
  }
  await page.setViewportSize({ width: 1366, height: 900 })
  await page.screenshot({
    path: fileURLToPath(new URL('../../../artifacts/login-cleanup.png', import.meta.url)),
    fullPage: true,
  })
  console.log(
    'PASS: login branding appears once; no horizontal overflow or clipped inputs at five viewport widths.',
  )
} finally {
  await browser?.close()
  server.kill()
}
