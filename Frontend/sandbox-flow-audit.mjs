import { chromium } from 'playwright';
import fs from 'node:fs/promises';
import crypto from 'node:crypto';

const base = 'https://urbaniq-backend-jesus2024-b0d6huewaubghcg7.brazilsouth-01.azurewebsites.net';
const statePath = '../artifacts/sandbox-flow-session.json';
const phase = process.argv[2] ?? 'prepare';
const browser = await chromium.launch({ channel: 'msedge', headless: true });
let state;
try {
  if (phase !== 'prepare') state = JSON.parse(await fs.readFile(statePath, 'utf8'));
  const context = await browser.newContext(state?.browserState ? { storageState: state.browserState } : {});
  const page = await context.newPage();
  async function api(path, data, method = 'GET') {
    const response = await context.request.fetch(base + '/api/v1' + path, {
      method, data, headers: state?.token ? { Authorization: 'Bearer ' + state.token } : {}, timeout: 45000,
    });
    if (!response.ok()) throw new Error(`${method} ${path}: ${response.status()} ${(await response.text()).slice(0, 500)}`);
    return response.json();
  }
  if (phase === 'prepare') {
    state = { email: `qa-sandbox-${crypto.randomUUID()}@example.invalid`, password: 'QA!' + crypto.randomBytes(6).toString('hex') };
    await api('/Auth/register', { name: 'Prueba Sandbox', email: state.email, password: state.password }, 'POST');
    const auth = await api('/Auth/login', { email: state.email, password: state.password }, 'POST');
    state.token = auth.accessToken;
    const config = await api('/Payment/config');
    if (!config.mercadoPagoEnabled || !config.mercadoPagoSandboxMode) throw new Error('Sandbox is not enabled');
    await api('/Address/add', { fullName: 'Prueba Sandbox', phoneNumber: '999999999', department: 'Lima', province: 'Lima', district: 'Comas', deliveryZone: 'LimaMetropolitana', houseName: 'Direccion ficticia de prueba - NO ENTREGAR', place: 'Comas', reference: 'PRUEBA SANDBOX - NO DESPACHAR', landMark: 'Prueba automatizada' }, 'POST');
    const products = await api('/Product/All?pageSize=100');
    for (const product of [...products.items].sort((a,b) => a.price - b.price)) {
      const detail = await api('/Product/' + product.id);
      const variant = detail.variants?.find(v => v.quantity > 0);
      if (!variant) continue;
      await api('/Cart/add', { productId: product.id, productVariantId: variant.id, quantity: 1 }, 'POST');
      state.product = product.productName;
      break;
    }
    if (!state.product) throw new Error('No in-stock test product found');
    await page.goto(base + '/login', { waitUntil: 'domcontentloaded' });
    await page.evaluate(auth => localStorage.setItem('ecommerce.auth', JSON.stringify({ user: auth.user, token: auth.accessToken })), auth);
    await page.goto(base + '/checkout', { waitUntil: 'domcontentloaded' });
    await page.getByRole('button', { name: 'Continuar al resumen del pedido' }).click();
    console.log('CHECKOUT_SUMMARY=' + (await page.locator('body').innerText()).slice(-5000));
  } else if (phase === 'checkout' || phase === 'gateway') {
    await page.goto(base + '/checkout', { waitUntil: 'domcontentloaded' });
    await page.getByRole('button', { name: 'Continuar al resumen del pedido' }).click();
    await page.getByRole('button', { name: 'Continuar al pago', exact: true }).click();
    await page.getByText('Tarjetas de prueba', { exact: true }).click();
    console.log('PAYMENT_OPTIONS=' + (await page.locator('body').innerText()).slice(-6500));
    console.log('BUTTONS=' + JSON.stringify(await page.getByRole('button').allTextContents()));
    if (phase === 'gateway') {
      const placedResponse = page.waitForResponse(r => r.url().includes('/Order/place-order') && r.request().method() === 'POST');
      await page.getByRole('button', { name: 'Continuar con tarjeta de prueba', exact: true }).click();
      const placed = await placedResponse;
      const result = await placed.json();
      state.orderId = result.orderId;
      console.log('PLACE_ORDER_HTTP=' + placed.status() + ' ORDER=' + state.orderId);
      await fs.writeFile(statePath, JSON.stringify(state));
      try { await page.waitForURL(url => url.hostname.includes('mercadopago'), { waitUntil: 'domcontentloaded', timeout: 45000 }); }
      catch { console.log('GATEWAY_ERROR=' + (await page.locator('body').innerText()).slice(-2000)); throw new Error('Gateway did not open'); }
      console.log('GATEWAY_URL=' + page.url());
      console.log('GATEWAY_BODY=' + (await page.locator('body').innerText()).slice(-12000));
      console.log('GATEWAY_INPUTS=' + JSON.stringify(await page.locator('input').evaluateAll(els => els.map(e => ({name:e.name,id:e.id,type:e.type,placeholder:e.placeholder})))));
    }
  } else if (phase === 'new-test-order') {
    const auth = await api('/Auth/login', { email: state.email, password: state.password }, 'POST');
    state.token = auth.accessToken;
    await fs.writeFile(statePath, JSON.stringify(state));
    const validation = await context.request.post(base + '/api/v1/Payment/mercadopago/verify', {
      headers: { Authorization: 'Bearer ' + state.token }, data: { orderId: state.orderId, paymentId: 'invalid' }
    });
    console.log('NEW_VERIFY_VALIDATION_HTTP=' + validation.status());
    if (validation.status() !== 400) console.log('VALIDATION_ERROR=' + (await validation.text()).slice(0, 1200));
    if (validation.status() !== 400) throw new Error('Updated payment verification endpoint is not ready');
    const products = await api('/Product/All?pageSize=100');
    let added = false;
    for (const product of [...products.items].sort((a,b) => a.price - b.price)) {
      const detail = await api('/Product/' + product.id);
      const variant = detail.variants?.find(v => v.quantity > 0);
      if (!variant) continue;
      await api('/Cart/add', { productId: product.id, productVariantId: variant.id, quantity: 1 }, 'POST');
      added = true; break;
    }
    if (!added) throw new Error('No test product available');
    const addresses = await api('/Address');
    const placed = await api('/Order/place-order', { addressId: addresses.items[0].addressId,
      transactionId: 'sandbox-audit-' + crypto.randomUUID(), paymentMethod: 'mercadopago', invoiceType: 'Boleta' }, 'POST');
    state.orderId = placed.orderId;
    await fs.writeFile(statePath, JSON.stringify(state));
    const checkout = await api('/Payment/mercadopago/checkout', { orderId: state.orderId }, 'POST');
    state.preferenceId = checkout.preferenceId;
    console.log('TEST_ORDER=' + state.orderId);
    console.log('TEST_CHECKOUT=' + checkout.checkoutUrl);
    await page.goto(checkout.checkoutUrl, {waitUntil:'domcontentloaded'});
  } else if (phase === 'buyer-login') {
    const response = await page.goto('https://www.mercadopago.com.pe/developers/panel', { waitUntil: 'domcontentloaded', timeout: 45000 });
    console.log('LOGIN_HTTP=' + response?.status());
    console.log('LOGIN_URL=' + page.url());
    console.log('LOGIN_BODY=' + (await page.locator('body').innerText()).slice(-7000));
    console.log('LOGIN_INPUTS=' + JSON.stringify(await page.locator('input').evaluateAll(els => els.map(e => ({name:e.name,id:e.id,type:e.type,placeholder:e.placeholder})))));
  } else if (phase === 'cleanup') {
    if (!state.orderId) throw new Error('No test order recorded');
    const before = await api('/Order/' + state.orderId);
    console.log('ORDER_BEFORE=' + JSON.stringify({ id: state.orderId, status: before.orderStatus, paid: before.isPaid }));
    if (!before.isPaid) {
      const result = await api('/Order/' + state.orderId + '/cancel', { reason: 'Prueba automatizada Sandbox: pasarela no completada, no despachar' }, 'POST');
      console.log('TEST_ORDER_CANCELLED=' + result.orderStatus);
    }
    const after = await api('/Order/' + state.orderId);
    console.log('ORDER_AFTER=' + JSON.stringify({ status: after.orderStatus, paid: after.isPaid }));
  } else if (phase === 'gateway-correct-url') {
    const preferenceId = process.argv[3] || new URL(state.url).searchParams.get('pref_id');
    if (!process.env.MP_AUDIT_TOKEN || !preferenceId) throw new Error('Missing sandbox preference audit configuration');
    const response = await context.request.get('https://api.mercadopago.com/checkout/preferences/' + encodeURIComponent(preferenceId), { headers: { Authorization: 'Bearer ' + process.env.MP_AUDIT_TOKEN } });
    if (!response.ok()) throw new Error('Could not read sandbox preference');
    const preference = await response.json();
    console.log('PREFERENCE=' + JSON.stringify({ apiStatus: response.status(), currency: preference.items?.[0]?.currency_id, amount: preference.items?.[0]?.unit_price, hasReturnUrls: Boolean(preference.back_urls?.success), hasNotificationUrl: Boolean(preference.notification_url) }));
    const gatewayResponse = await page.goto(preference.init_point, { waitUntil: 'domcontentloaded', timeout: 45000 });
    console.log('GATEWAY_HTTP=' + gatewayResponse?.status());
    console.log('GATEWAY_URL=' + page.url());
    console.log('GATEWAY_BODY=' + (await page.locator('body').innerText()).slice(-12000));
    console.log('GATEWAY_INPUTS=' + JSON.stringify(await page.locator('input').evaluateAll(els => els.map(e => ({name:e.name,id:e.id,type:e.type,placeholder:e.placeholder})))));
  } else {
    await page.goto(state.url, { waitUntil: 'domcontentloaded', timeout: 45000 });
    console.log('URL=' + page.url());
    console.log('BODY=' + (await page.locator('body').innerText()).slice(-10000));
    console.log('INPUTS=' + JSON.stringify(await page.locator('input').evaluateAll(els => els.map(e => ({name:e.name,id:e.id,type:e.type,placeholder:e.placeholder})))));
  }
  state.url = page.url();
  state.browserState = await context.storageState();
  await fs.writeFile(statePath, JSON.stringify(state));
} finally { await browser.close(); }
