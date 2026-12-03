import { chromium } from 'playwright';

const FRONTEND = 'http://localhost:5173';
const browser = await chromium.launch();
const page = await (await browser.newContext()).newPage();

page.on('request', (r) => {
  const u = r.url();
  if (u.includes('/api/')) console.log('REQ ', r.method(), u.replace('http://localhost:5173', ''));
});
page.on('requestfailed', (r) => console.log('FAIL', r.method(), r.url(), r.failure()?.errorText));
page.on('response', (r) => {
  if (r.url().includes('/api/')) console.log('RES ', r.status(), r.url().replace('http://localhost:5173', ''));
});
page.on('pageerror', (e) => console.log('PAGEERROR', e.message));
page.on('console', (m) => { if (m.type() === 'error' || m.type() === 'warning') console.log('CONSOLE', m.type(), m.text().slice(0, 300)); });

await page.goto(FRONTEND + '/login');
await page.fill('input[type="email"]', 'dawit@gmail.com');
await page.fill('input[type="password"]', '123456');
await page.click('button:has-text("Sign In")');
await page.waitForTimeout(2500);
console.log('=== clicking sidebar Users link ===');
await page.click('a[href="/users"]');
await page.waitForTimeout(4000);
console.log('URL:', page.url(), '| rows:', await page.locator('tbody tr').count());
console.log('table area:', (await page.locator('table').innerText().catch(() => 'no table')).slice(0, 300));
await browser.close();
