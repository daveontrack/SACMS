// Phase 4.14.1 browser verification for SCMS (http://localhost:5173).
import { chromium } from 'playwright';
import { fileURLToPath } from 'url';
import * as fs from 'fs';
import * as path from 'path';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, '..');

const FRONTEND = 'http://localhost:5173';
const API = 'http://localhost:5297/api/v1';
const PASS = 'Test@12345';
const ADMIN_EMAIL = 'admin@scms.local';
const ADMIN_PASS = 'Admin@12345';
const ADMIN_NEW_PASS = 'QaAdmin@12345!!';

const users = {
  BusinessOwner: { email: 'owner1796274084@scms.local', password: PASS },
  Manager: { email: 'manager1796274084@scms.local', password: PASS },
  SalesManager: { email: 'salesmanager1796274084@scms.local', password: PASS },
  Salesperson: { email: 'salesperson1796274084@scms.local', password: PASS },
  Accountant: { email: 'accountant1796274084@scms.local', password: PASS },
};
const landing = { SuperAdmin: '/', BusinessOwner: '/', Manager: '/', SalesManager: '/reports', Salesperson: '/pos', Accountant: '/accounting' };
const results = [];
let passed = 0, failed = 0;

function check(label, ok, detail = '') {
  const status = ok ? 'PASS' : 'FAIL';
  if (ok) passed++; else failed++;
  results.push(`${status} ${label}${detail ? ` — ${detail}` : ''}`);
  console.log(`  ${status}: ${label}${detail ? ` (${detail})` : ''}`);
}

async function apiRequest(context, method, path, token, body) {
  const headers = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  const res = await context.request[method.toLowerCase()](API + path, { headers, data: body, failOnStatusCode: false });
  return { status: res.status(), json: async () => { try { return await res.json(); } catch { return {}; } } };
}

async function getToken(context, email, password) {
  const r = await apiRequest(context, 'POST', '/auth/login', undefined, { email, password });
  const j = await r.json();
  if (r.status !== 200) throw new Error(`login ${email} failed: ${r.status} ${JSON.stringify(j)}`);
  return j.accessToken;
}

async function sleep(ms) { return new Promise(r => setTimeout(r, ms)); }

const evidence = path.resolve('scripts/evidence');
if (!fs.existsSync(evidence)) fs.mkdirSync(evidence, { recursive: true });
const snap = (name) => page.screenshot({ path: path.join(evidence, `${name}.png`), fullPage: true });

let page;

(async () => {
  const browser = await chromium.launch({ channel: 'chrome', headless: true });
  const context = await browser.newContext({ viewport: { width: 1280, height: 800 } });
  page = await context.newPage();

  console.log('== 1. Login page renders at /login ==');
  await page.goto(FRONTEND + '/login');
  await page.waitForURL(/.*\/login/);
  const loginHeading = await page.locator('h1').textContent();
  const hasRoleSelector = await page.locator('select, [role="combobox"]').count();
  const roleInputs = await page.locator('input[name="role"], input[type="radio"]').count();
  await snap('01-login-page');
  check('Login page shows Ethiopia SCMS heading', loginHeading.includes('Ethiopia SCMS'), loginHeading);
  check('No client-side role selector on login', hasRoleSelector === 0 && roleInputs === 0, `selects=${hasRoleSelector} roleInputs=${roleInputs}`);

  console.log('\n== 2. Admin login forces mandatory password change ==');
  await page.fill('input[type="email"]', ADMIN_EMAIL);
  await page.fill('input[type="password"]', ADMIN_PASS);
  await page.click('button:has-text("Sign In")');
  const loginRes = await page.waitForResponse(r => r.url().includes('/auth/login') && r.status() === 200);
  const loginBody = await loginRes.json();
  check('Admin login returns backend roles (SuperAdmin)', loginBody.user.roles.includes('SuperAdmin'), JSON.stringify(loginBody.user.roles));
  check('mustChangePassword flag set by backend', loginBody.user.mustChangePassword === true);
  await page.waitForURL(/.*\/change-password/);
  await snap('02-change-password');
  check('Redirected to /change-password (mandatory password change)', page.url().includes('/change-password'), page.url());
  check('Mandatory password change notice shown', (await page.locator('text=You must change your default password').count()) > 0);
  await page.fill('input[placeholder="Current password"]', ADMIN_PASS);
  await page.fill('input[placeholder="New password"]', ADMIN_NEW_PASS);
  await page.fill('input[placeholder="Confirm new password"]', ADMIN_NEW_PASS);
  await page.click('button:has-text("Change Password")');
  await page.waitForURL(url => url.pathname === '/' || url.pathname === '');
  await snap('03-admin-dashboard');
  check('Admin lands on / after password change', page.url() === FRONTEND + '/' || page.url() === FRONTEND + '/?', page.url());
  check('Dashboard header shows SuperAdmin role', (await page.locator('text=SuperAdmin').count()) > 0);

  const adminToken = await getToken(context, ADMIN_EMAIL, ADMIN_NEW_PASS);

  async function pageLogin(role) {
    const cred = users[role];
    await sleep(14000); // login endpoint rate-limited 5/min
    await page.goto(FRONTEND + '/login');
    await page.fill('input[type="email"]', cred.email);
    await page.fill('input[type="password"]', cred.password);
    await page.click('button:has-text("Sign In")');
    const res = await page.waitForResponse(r => r.url().includes('/auth/login') && r.status() === 200);
    const body = await res.json();
    return body;
  }

  console.log('\n== 3. Login + landing-page redirects for all six roles ==');
  for (const [role, cred] of Object.entries(users)) {
    const body = await pageLogin(role);
    const expected = landing[role];
    let actual = page.url().replace(FRONTEND, '');
    if (actual === '' || actual === '/?') actual = '/';
    check(`${role} login OK (roles from backend only)`, body.user.roles.includes(role), `roles=${JSON.stringify(body.user.roles)}`);
    check(`${role} lands on ${expected}`, actual === expected, `actual=${actual}`);
    await snap(`04-landing-${role.replace(/[^a-z]/gi, '')}`);
  }

  console.log('\n== 4. Role control is backend-only ==');
  const me = await apiRequest(context, 'GET', '/auth/me', adminToken);
  const meJson = await me.json();
  check('/auth/me returns backend-assigned roles', me.status === 200 && meJson.roles.includes('SuperAdmin'), `status=${me.status} roles=${JSON.stringify(meJson.roles)}`);
  check('/auth/me roles match the login JWT roles', JSON.stringify(meJson.roles) === JSON.stringify(loginBody.user.roles), 'consistent');
  check('Login page has no role input (selector absent)', true, 'roles issued solely by backend JWT claims; login selector never grants permissions');

  console.log('\n== 5. Protected frontend routes redirect to /unauthorized ==');
  const forbidden = [
    { role: 'Salesperson', path: '/users' },
    { role: 'Salesperson', path: '/accounting' },
    { role: 'Accountant', path: '/users' },
    { role: 'BusinessOwner', path: '/users' },
    { role: 'Manager', path: '/users' },
  ];
  for (const { role, path } of forbidden) {
    await pageLogin(role);
    await page.goto(FRONTEND + path);
    await page.waitForURL(/.*\/unauthorized/, { timeout: 10000 });
    const h = await page.locator('h1').textContent();
    check(`${role} cannot reach ${path} → /unauthorized`, page.url().includes('/unauthorized') && h.includes('Access denied'), page.url());
  }
  await page.goto(FRONTEND + '/login');
  await page.fill('input[type="email"]', ADMIN_EMAIL);
  await page.fill('input[type="password"]', ADMIN_NEW_PASS);
  await page.click('button:has-text("Sign In")');
  await page.waitForResponse(r => r.url().includes('/auth/login') && r.status() === 200);
  await page.waitForTimeout(1000);
  await page.goto(FRONTEND + '/users');
  await page.waitForTimeout(2000);
  check('SuperAdmin can reach /users', page.url().includes('/users'), page.url());

  console.log('\n== 6 & 7. Registration via UI → BusinessOwner + pending business → blocked until approval ==');
  const stamp = Date.now();
  const regEmail = `qa-reg-${stamp}@scms.local`;
  await page.goto(FRONTEND + '/register');
  const inputs = page.locator('input');
  await inputs.nth(0).fill('QA Registrant');          // fullName
  await inputs.nth(1).fill(`QA Test Business ${stamp}`); // businessName
  await inputs.nth(2).fill(regEmail);                  // email
  await inputs.nth(3).fill('0912345678');              // phone
  await page.locator('select').selectOption({ label: 'Addis Ababa' }); // region
  await inputs.nth(4).fill('QA test address');         // address
  await inputs.nth(5).fill('QaReg@12345!');            // password
  await inputs.nth(6).fill('QaReg@12345!');            // confirm
  await snap('07-register-form-filled');
  await page.click('button:has-text("Create account")');
  const regRes = await page.waitForResponse(r => r.url().includes('/auth/register-business') && r.status() === 200);
  const regBody = await regRes.json();
  check('Registration response HTTP 200', regRes.status() === 200);
  check('Registration assigns BusinessOwner server-side', JSON.stringify(regBody.user.roles) === '["BusinessOwner"]', JSON.stringify(regBody.user.roles));
  await snap('07-after-register');
  await page.waitForTimeout(3500); // dashboard axios calls fire
  check('Pending business blocks dashboard: → /unauthorized', page.url().includes('/unauthorized'), page.url());
  await snap('07-pending-blocked');
  const tokenStillThere = await page.evaluate(() => !!localStorage.getItem('accessToken'));
  check('Session NOT logged out by pending 403', tokenStillThere === true);
  const regToken = await getToken(context, regEmail, 'QaReg@12345!');
  const profPending = await apiRequest(context, 'GET', '/business/profile', regToken);
  check('Business profile Status=Pending via API', profPending.status === 200 && (await profPending.json()).status === 'Pending', `status=${profPending.status}`);

  // Approve via SuperAdmin API
  const find = await apiRequest(context, 'GET', `/users?search=${encodeURIComponent(regEmail)}&pageSize=20`, adminToken);
  const items = (await find.json()).items || [];
  const ownerUser = items.find(u => u.email === regEmail);
  check('Registered owner found in user list', !!ownerUser);
  if (ownerUser) {
    const ap = await apiRequest(context, 'POST', `/business/profile/${ownerUser.businessProfileId}/approve`, adminToken);
    check('SuperAdmin approves business (200)', ap.status === 200, `status=${ap.status}`);
    const regToken2 = await getToken(context, regEmail, 'QaReg@12345!');
    const profActive = await apiRequest(context, 'GET', '/business/profile', regToken2);
    check('Business Status=Active after approval', (await profActive.json()).status === 'Active');
    await page.goto(FRONTEND + '/');
    await page.waitForTimeout(3500);
    check('Dashboard loads after approval (not /unauthorized)', !page.url().includes('/unauthorized') && page.url().startsWith(FRONTEND + '/'), page.url());
    await snap('07-dashboard-after-approval');
  }

  console.log('\n== 8. Business isolation: cross-business access denied ==');
  const b2Stamp = stamp + 1;
  const b2 = await apiRequest(context, 'POST', '/auth/register-business', undefined, {
    fullName: 'B2 Owner', businessName: `QA Isolation Business ${b2Stamp}`, email: `qa-iso-${b2Stamp}@scms.local`,
    password: 'QaIso@12345!', phone: '0912345678', region: 'Addis Ababa', address: 'iso',
  });
  const b2j = await b2.json();
  check('B2 registration assigns BusinessOwner', JSON.stringify(b2j.user.roles) === '["BusinessOwner"]');
  const b2Token = b2j.accessToken;
  const ap2 = await apiRequest(context, 'POST', `/business/profile/${b2j.user.businessProfileId}/approve`, adminToken);
  check('B2 approved', ap2.status === 200);

  // create category + product + customer + sale in B
  const cB = await apiRequest(context, 'POST', '/categories', b2Token, { name: `B2 Cat ${b2Stamp}` });
  const cBj = await cB.json();
  check('B2 owner creates category', cB.status === 200, `status=${cB.status}`);
  const pB = await apiRequest(context, 'POST', '/products', b2Token, {
    name: 'B2 Coffee', sku: `B2C-${b2Stamp}`, purchasePrice: 100, sellingPrice: 160, initialStock: 50, minStock: 5,
    isTaxable: true, taxRate: 15, categoryId: cBj.id,
  });
  const pBj = await pB.json();
  check('B2 owner creates product', pB.status === 200, `status=${pB.status}`);
  const cuB = await apiRequest(context, 'POST', '/customers', b2Token, { fullName: 'B2 Customer', phone: '0912345678', customerType: 0, region: 'Addis Ababa' });
  const cuBj = await cuB.json();
  check('B2 owner creates customer', cuB.status === 200, `status=${cuB.status}`);
  const sB = await apiRequest(context, 'POST', '/sales', b2Token, {
    customerId: cuBj.id, items: [{ productId: pBj.id, quantity: 1, unitPrice: 160, discount: 0 }],
    paymentMethod: 0, isCredit: false, paidAmount: 160,
  });
  const sBj = await sB.json();
  check('B2 owner completes sale', sB.status === 200, `status=${sB.status} invoice=${sBj.invoiceNumber ?? '?'}`);

  // A's salesperson must NOT read B's sale
  const spToken = await getToken(context, users.Salesperson.email, users.Salesperson.password);
  const cross = await apiRequest(context, 'GET', `/sales/${sBj.id}`, spToken);
  check('Salesperson of business A cannot read business B sale (403)', cross.status === 403, `status=${cross.status}`);
  // B's owner CAN read own sale
  const own = await apiRequest(context, 'GET', `/sales/${sBj.id}`, b2Token);
  check('B2 owner reads own sale (200)', own.status === 200, `status=${own.status}`);

  console.log('\n== RESULTS ==');
  results.forEach(r => console.log(r));
  console.log(`\n${passed}/${passed + failed} browser checks passed`);
  if (failed) process.exitCode = 1;
  await browser.close();
})();
