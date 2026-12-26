import { test, expect } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';

// Hermetic network: serve three@0.180.0 from the local npm package instead of
// jsDelivr (the importmap in index.html resolves bare 'three' the same way in
// the real deployment), and abort external GLB hosts so the built-in vehicle
// fallback models are exercised deterministically.
async function hermetic(page, errors) {
  page.on('pageerror', (err) => errors.push(String(err?.message || err)));
  await page.route('https://cdn.jsdelivr.net/**', async (route) => {
    const url = new URL(route.request().url());
    const marker = '/three@0.180.0/';
    const at = url.pathname.indexOf(marker);
    if (at < 0) return route.abort();
    const rel = decodeURIComponent(url.pathname.slice(at + marker.length));
    const file = path.join(process.cwd(), 'node_modules', 'three', rel);
    if (!rel || rel.includes('..') || !fs.existsSync(file)) return route.abort();
    return route.fulfill({
      path: file,
      contentType: rel.endsWith('.js') || rel.endsWith('.mjs') ? 'text/javascript' : 'application/octet-stream',
    });
  });
  await page.route(/toolbenchdev\.com|tevy\.dev/, (route) => route.abort());
}

async function bootToCity(page) {
  await page.goto('/');
  await expect(page.locator('#load')).toHaveCount(0, { timeout: 60000 });
  await expect(page.locator('#menu')).toBeVisible();
  await expect(page.locator('canvas').first()).toBeVisible();
  await page.getByRole('button', { name: /ПРОДОЛЖИТЬ ИГРУ/ }).click();
  await expect(page.locator('#menu')).toBeHidden();
}

async function inCar(page) {
  return page.locator('#spd').evaluate((el) => el.style.display !== 'none').catch(() => false);
}

async function speedKmh(page) {
  const text = await page.locator('#spd').innerText().catch(() => '');
  const match = text.match(/(\d+)\s*км\/ч/);
  return match ? Number(match[1]) : 0;
}

// Closed-loop walk toward a point using the game's test hook (window.__LC).
// On foot with yaw 0: W=+z, S=-z, A=+x, D=-x. Re-reads the position every
// burst so slow headless rendering only stretches wall-clock time.
async function walkToward(page, tx, tz, { stopAt = 4, timeoutMs = 120000 } = {}) {
  const deadline = Date.now() + timeoutMs;
  const held = new Set();
  const trail = [];
  const setKeys = async (want) => {
    for (const k of [...held]) if (!want.includes(k)) { await page.keyboard.up(k); held.delete(k); }
    for (const k of want) if (!held.has(k)) { await page.keyboard.down(k); held.add(k); }
  };
  try {
    while (Date.now() < deadline) {
      // The game pauses on window blur / hidden tab / pointerlock loss and
      // clears held keys; in headless CI that can re-open the menu mid-walk.
      // Resume and re-press so navigation stays closed-loop.
      if (await page.locator('#menu').isVisible().catch(() => false)) {
        await page.getByRole('button', { name: /ПРОДОЛЖИТЬ ИГРУ/ }).click().catch(() => {});
        await setKeys([]);
        await page.waitForTimeout(300);
        continue;
      }
      const pos = await page.evaluate(() => window.__LC?.player());
      expect(pos, 'window.__LC test hook must expose the player position').toBeTruthy();
      trail.push(`${pos.x.toFixed(1)},${pos.z.toFixed(1)}`);
      if (trail.length > 14) trail.shift();
      const dx = tx - pos.x;
      const dz = tz - pos.z;
      const dist = Math.hypot(dx, dz);
      if (dist < stopAt) { await setKeys([]); return { ok: true, trail }; }
      const want = [];
      if (dist > 9) want.push('Shift');
      if (dz > 1) want.push('w'); else if (dz < -1) want.push('s');
      if (dx > 1) want.push('a'); else if (dx < -1) want.push('d');
      await setKeys(want);
      await page.waitForTimeout(700);
    }
    const state = await page.evaluate(() => window.__LC?.state()).catch(() => null);
    return { ok: false, trail, state };
  } finally {
    await setKeys([]).catch(() => {});
  }
}

test('desktop: city loads without page errors, walk to own car, drive and exit', async ({ page }) => {
  const errors = [];
  await hermetic(page, errors);
  await bootToCity(page);

  const shot = await page.screenshot();
  expect(shot.length, '3D scene screenshot should not be blank').toBeGreaterThan(8000);

  // Spawn is (0,0); the garage row with owned cars is around (-17..17, -13).
  const walk = await walkToward(page, -17.5, -13);
  expect(walk.ok, `player should be able to walk to the garage row (trail: ${walk.trail?.join(' | ')}; state: ${JSON.stringify(walk.state)})`).toBe(true);

  let boarded = false;
  for (let attempt = 0; attempt < 10 && !boarded; attempt++) {
    if (await page.locator('#menu').isVisible().catch(() => false)) {
      await page.keyboard.press('Escape');
      await page.waitForTimeout(300);
    }
    await page.keyboard.press('e');
    await page.waitForTimeout(700);
    boarded = await inCar(page);
    if (!boarded) await walkToward(page, -17.5, -13, { timeoutMs: 15000 });
  }
  expect(boarded, 'pressing E near an owned garage car must board it').toBe(true);

  await page.keyboard.down('w');
  await expect
    .poll(() => speedKmh(page), { timeout: 30000, message: 'car should accelerate with W' })
    .toBeGreaterThan(8);
  await page.keyboard.up('w');

  const driveShot = await page.screenshot();
  expect(driveShot.length).toBeGreaterThan(8000);

  await page.keyboard.down('s');
  await expect
    .poll(() => speedKmh(page), { timeout: 30000, message: 'car should brake down to exit speed' })
    .toBeLessThan(15);
  await page.keyboard.up('s');

  await page.keyboard.press('e');
  await expect
    .poll(() => inCar(page), { timeout: 15000, message: 'E at low speed should exit the car' })
    .toBe(false);

  expect(errors, 'no uncaught page errors during the whole flow').toEqual([]);
});

test('mobile portrait: touch layout, tap to start and joystick drag', async ({ browser }) => {
  const errors = [];
  const context = await browser.newContext({
    viewport: { width: 390, height: 844 },
    isMobile: true,
    hasTouch: true,
    deviceScaleFactor: 2,
    userAgent:
      'Mozilla/5.0 (Linux; Android 13; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.6778.33 Mobile Safari/537.36',
  });
  const page = await context.newPage();
  await hermetic(page, errors);
  await page.goto('/');
  await expect(page.locator('#load')).toHaveCount(0, { timeout: 60000 });

  await expect
    .poll(() => page.evaluate(() => document.body.classList.contains('t')), { timeout: 15000 })
    .toBe(true);
  const dims = await page.evaluate(() => ({ w: window.innerWidth, h: window.innerHeight }));
  expect(dims.h, 'portrait viewport height should exceed width').toBeGreaterThan(dims.w);
  await expect(page.locator('#joy')).toBeVisible();

  await page.getByRole('button', { name: /ПРОДОЛЖИТЬ ИГРУ/ }).tap();
  await expect(page.locator('#menu')).toBeHidden();

  const rect = await page.locator('#joy').boundingBox();
  expect(rect, 'joystick must have a rendered box').toBeTruthy();
  const cx = rect.x + rect.width / 2;
  const cy = rect.y + rect.height / 2;
  const cdp = await context.newCDPSession(page);
  await cdp.send('Input.dispatchTouchEvent', {
    type: 'touchStart',
    touchPoints: [{ x: cx, y: cy, id: 1 }],
  });
  await cdp.send('Input.dispatchTouchEvent', {
    type: 'touchMove',
    touchPoints: [{ x: cx + 40, y: cy, id: 1 }],
  });
  await page.waitForTimeout(400);
  const knobTransform = await page.locator('#knob').evaluate((el) => el.style.transform);
  expect(knobTransform, 'knob should follow the touch drag').toContain('translate');
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });

  const shot = await page.screenshot();
  expect(shot.length, 'portrait scene screenshot should not be blank').toBeGreaterThan(8000);
  expect(errors, 'no uncaught page errors on mobile flow').toEqual([]);
  await context.close();
});

test('audio settings: four volume sliders are accessible and persist after reload', async ({ page }) => {
  const errors = [];
  await hermetic(page, errors);
  await bootToCity(page);

  await page.keyboard.press('Escape');
  await page.getByRole('button', { name: /НАСТРОЙКИ/ }).click();
  await page.getByRole('button', { name: /Громкость звука/ }).click();

  const sliders = page.locator('#audioSettings input[type="range"]');
  await expect(sliders).toHaveCount(4);
  for (const name of ['Музыка', 'Двигатель', 'Эффекты', 'Окружение']) {
    await expect(page.getByRole('slider', { name })).toBeVisible();
  }

  const music = page.getByRole('slider', { name: 'Музыка' });
  await music.evaluate((el) => {
    el.value = '0.3';
    el.dispatchEvent(new Event('input', { bubbles: true }));
    el.dispatchEvent(new Event('change', { bubbles: true }));
  });

  await expect.poll(async () => page.evaluate(() => {
    const save = JSON.parse(localStorage.getItem('lastcity1') || '{}');
    return save.volMusic;
  })).toBe(0.3);

  await page.reload();
  await expect(page.locator('#load')).toHaveCount(0, { timeout: 60000 });
  await page.getByRole('button', { name: /НАСТРОЙКИ/ }).click();
  await page.getByRole('button', { name: /Громкость звука/ }).click();
  await expect(page.getByRole('slider', { name: 'Музыка' })).toHaveValue('0.3');
  expect(errors, 'no uncaught page errors while using audio settings').toEqual([]);
});
