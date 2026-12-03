import { chromium } from 'playwright';
const browser = await chromium.launch({ channel: 'chrome', headless: true });
const page = await browser.newPage();
const msgs = [];
page.on('console', m => msgs.push(`${m.type()}: ${m.text()}`));
page.on('pageerror', e => msgs.push(`PAGE ERROR: ${e.message}`));
page.on('response', r => { if (r.url().includes('/auth/')) msgs.push(`RESP ${r.status()} ${r.url().split('/api/v1/')[1]}`); });
await page.goto('http://localhost:5173/login');
await page.fill('input[type="email"]', 'admin@scms.local');
await page.fill('input[type="password"]', 'Admin@12345');
await page.click('button:has-text("Sign In")');
let loginStatus = null;
try {
  const r = await page.waitForResponse(r => r.url().includes('/auth/login'), { timeout: 15000 });
  loginStatus = r.status();
} catch (e) { loginStatus = 'NO-RESPONSE'; }
console.log('login status:', loginStatus);
console.log('url after click:', page.url());
await page.waitForTimeout(1500);
console.log('url after 1.5s:', page.url());
console.log('content:', await page.content());
console.log('msgs:', msgs.slice(-25));
await page.screenshot({ path: 'scripts/evidence/dbg-changepw.png', fullPage: true });
await browser.close();
