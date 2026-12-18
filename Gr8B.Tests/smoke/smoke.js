// Smoke test przeglądarkowy (TSK-067, US-036). Użycie: node smoke.js <katalog-hosta> <etykieta> <wyjście.json>
// Katalog hosta zawiera url.txt i credentials.txt (login, hasło). Przeglądarka: Microsoft Edge, albo ścieżka
// z GR8B_SMOKE_BROWSER (np. Google Chrome), jeśli Edge nie jest zainstalowany. Host: SmokeHost (SQLite) albo
// aplikacja uruchomiona na izolowanym PostgreSQL (wtedy ekrany ERP, w tym Home, działają naprawdę).
const { chromium } = require('playwright-core');
const fs = require('fs');
const [dir, label, out] = process.argv.slice(2);
const base = fs.readFileSync(dir + '/url.txt', 'utf8').trim();
const [user, pass] = fs.readFileSync(dir + '/credentials.txt', 'utf8').split('\n');
(async () => {
  const browser = await chromium.launch(process.env.GR8B_SMOKE_BROWSER ? { executablePath: process.env.GR8B_SMOKE_BROWSER, headless: true } : { channel: 'msedge', headless: true });
  const ctx = await browser.newContext();
  const page = await ctx.newPage();
  const res = { label, base, scenarios: {} };
  let cur = 'init';
  const log = () => (res.scenarios[cur] ??= { console: [], failed: [], localAssets: [], notes: [] });
  page.on('console', m => { if (['error', 'warning'].includes(m.type())) log().console.push(m.type() + ': ' + m.text().slice(0, 200)); });
  page.on('pageerror', e => log().console.push('pageerror: ' + String(e).slice(0, 200)));
  page.on('requestfailed', r => log().failed.push('FAILED ' + r.method() + ' ' + r.url().replace(base, '') + ' ' + (r.failure()?.errorText ?? '')));
  page.on('response', r => {
    const u = r.url(); const local = u.startsWith(base);
    if (r.status() >= 400) log().failed.push(r.status() + ' ' + r.request().method() + ' ' + (local ? u.replace(base, '') : u));
    if (local && /\.(js|css)(\?|$)/.test(u)) log().localAssets.push(r.status() + ' ' + u.replace(base, '').split('?')[0]);
  });
  const step = async (name, fn) => { cur = name; try { await fn(); } catch (e) { log().notes.push('EXCEPTION: ' + String(e).split('\n')[0]); } };

  await step('1-login-public', async () => {
    await page.goto(base + '/Account/Login', { waitUntil: 'networkidle' });
    await page.fill('input[name=Username]', 'nieistnieje');
    await page.fill('input[name=Password]', 'zlehaslo');
    await page.click('button[type=submit]');
    await page.waitForLoadState('networkidle');
    log().notes.push('po błędnym logowaniu url=' + page.url().replace(base, '') + ', komunikat: ' + (await page.locator('.text-danger, .alert-danger').allInnerTexts()).join(' | ').slice(0, 150));
  });
  await step('2-login-ok', async () => {
    await page.goto(base + '/Account/Login', { waitUntil: 'networkidle' });
    await page.fill('input[name=Username]', user);
    await page.fill('input[name=Password]', pass);
    await Promise.all([page.waitForNavigation({ waitUntil: 'networkidle' }), page.click('button[type=submit]')]);
    log().notes.push('po zalogowaniu url=' + page.url().replace(base, ''));
  });
  await step('3-roles-create-validation', async () => {
    await page.goto(base + '/Admin/Roles/Create', { waitUntil: 'networkidle' });
    log().notes.push('jQuery=' + (await page.evaluate(() => typeof window.jQuery)) + ', $.validator=' + (await page.evaluate(() => typeof window.jQuery?.validator)) + ', unobtrusive=' + (await page.evaluate(() => typeof window.jQuery?.validator?.unobtrusive)));
    await page.click('form[action*=Create] button[type=submit]');
    await page.waitForLoadState('networkidle');
    log().notes.push('walidacja pustej nazwy: ' + (await page.locator('.text-danger').allInnerTexts()).join('|').slice(0, 120) + ' url=' + page.url().replace(base, ''));
  });
  await step('4-user-modal-ajax-csrf', async () => {
    await page.goto(base + '/User', { waitUntil: 'networkidle' });
    await page.click('button[data-bs-target="#createUserModal"]');
    await page.waitForSelector('#createUserModal.show', { timeout: 5000 });
    log().notes.push('modal otwarty');
    await page.fill('#createUserForm input[name=Email]', 'smoke-' + label + Date.now() + '@example.test');
    await page.fill('#createUserForm input[name=Password]', 'Sm0ke!' + Date.now());
    await page.fill('#createUserForm input[name=FirstName]', 'Smoke');
    const role = await page.locator('#createUserForm select[name=Role] option').evaluateAll(o => (o.find(x => x.value) || {}).value);
    if (role) await page.selectOption('#createUserForm select[name=Role]', role);
    const [resp] = await Promise.all([
      page.waitForResponse(r => r.url().includes('/User/AjaxCreate')),
      page.click('#createUserForm button[type=submit]')]);
    log().notes.push('AjaxCreate status=' + resp.status() + ', nagłówek CSRF wysłany=' + !!resp.request().headers()['requestverificationtoken']);
    await page.waitForTimeout(800);
    const toasts = await page.locator('.toastify').allInnerTexts();
    log().notes.push('liczba toastów=' + toasts.length + ' [' + toasts.join('|').slice(0, 80) + '], modal zamknięty=' + !(await page.locator('#createUserModal.show').count()));
    // negatywny: żądanie bez tokenu
    const bad = (await page.request.post(base + '/User/AjaxCreate', { data: {} })).status();
    log().notes.push('POST bez tokenu status=' + bad);
  });
  await step('5-home-dashboard', async () => {
    await page.goto(base + '/Home', { waitUntil: 'networkidle' });
    await page.waitForTimeout(800);
    log().notes.push('status strony=' + (await page.title()) + ', Chart=' + (await page.evaluate(() => typeof window.Chart)) + ', bootstrap=' + (await page.evaluate(() => typeof window.bootstrap)) + ', sidebar=' + (await page.locator('#accordionSidebar').count())
      + ', wykresy zainicjowane=' + (await page.evaluate(() => ['myPieChart', 'myAreaChart'].map(id => !!(window.Chart && Chart.getChart(id))).join('/'))));
  });
  fs.writeFileSync(out, JSON.stringify(res, null, 2));
  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });