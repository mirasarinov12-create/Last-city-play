import { test, expect } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';

// Hermetic network: serve three@0.180.0 from the local npm package instead of
// jsDelivr (the importmap in index.html resolves bare 'three' the same way in
// the real deployment), and abort external GLB hosts so the built-in vehicle
// fallback models are exercised deterministically.
async function hermetic(page, errors, consoleErrors = []) {
  page.on('pageerror', (err) => errors.push(String(err?.message || err)));
  page.on('console', (msg) => {
    if (msg.type() !== 'error') return;
    const text = msg.text();
    // Blocked GLB hosts / aborted resource fetches are expected noise in
    // hermetic mode; genuine JS or WebGL runtime errors must fail the test.
    if (/Failed to load resource|toolbenchdev|tevy\.dev/i.test(text)) return;
    consoleErrors.push(text);
  });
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

// Hold keys continuously until the hook-reported position satisfies `done`
// (or the deadline passes). Continuous hold is essential: at ~1 FPS in
// software-rendered CI, short key bursts can fall entirely between frames,
// and a long closed-loop walk oscillates around its target.
async function holdWalk(page, keys, done, { timeoutMs = 60000 } = {}) {
  const deadline = Date.now() + timeoutMs;
  const from = await page.evaluate(() => window.__LC?.player());
  expect(from, 'window.__LC test hook must expose the player position').toBeTruthy();
  let last = from;
  try {
    for (const k of keys) await page.keyboard.down(k);
    while (Date.now() < deadline) {
      // The game pauses on window blur / hidden tab / pointerlock loss and
      // clears held keys; in headless CI that can re-open the menu mid-walk.
      if (await page.locator('#menu').isVisible().catch(() => false)) {
        await page.getByRole('button', { name: /ПРОДОЛЖИТЬ ИГРУ/ }).click().catch(() => {});
        for (const k of keys) await page.keyboard.up(k);
        await page.waitForTimeout(300);
        for (const k of keys) await page.keyboard.down(k);
        continue;
      }
      last = await page.evaluate(() => window.__LC?.player());
      if (done(from, last)) return { ok: true, from, to: last };
      await page.waitForTimeout(600);
    }
    return { ok: false, from, to: last };
  } finally {
    for (const k of keys) await page.keyboard.up(k).catch(() => {});
  }
}

test('desktop: city loads without page errors, walk and strafe, board own car, drive and exit', async ({ page }) => {
  const errors = [];
  const consoleErrors = [];
  await hermetic(page, errors, consoleErrors);
  await bootToCity(page);

  const shot = await page.screenshot();
  expect(shot.length, '3D scene screenshot should not be blank').toBeGreaterThan(8000);

  // On-foot controls in the open spawn plaza: W must displace the player
  // +z, A must displace +x (yaw is 0 after spawn; step(): mx=-ix, so
  // KeyA gives ix=-1 and mx=+1 — verified against the live game).
  const fwd = await holdWalk(page, ['Shift', 'w'], (a, b) => b.z - a.z >= 4, { timeoutMs: 60000 });
  expect(fwd.ok, `holding W+Shift should walk forward (from ${JSON.stringify(fwd.from)} to ${JSON.stringify(fwd.to)})`).toBe(true);
  const strafe = await holdWalk(page, ['a'], (a, b) => b.x - a.x >= 2.5, { timeoutMs: 45000 });
  expect(strafe.ok, `holding A should strafe +x at yaw 0 (from ${JSON.stringify(strafe.from)} to ${JSON.stringify(strafe.to)})`).toBe(true);

  // Camera: pointer drag on the canvas must rotate the view (yaw changes).
  const cam0 = await page.evaluate(() => window.__LC?.player());
  await page.mouse.move(640, 360);
  await page.mouse.down();
  await page.mouse.move(840, 360, { steps: 15 });
  await page.mouse.up();
  let cam1 = cam0;
  const camDeadline = Date.now() + 15000;
  while (Date.now() < camDeadline) {
    cam1 = await page.evaluate(() => window.__LC?.player());
    if (Math.abs((cam1?.yaw ?? 0) - (cam0?.yaw ?? 0)) > 0.05) break;
    await page.waitForTimeout(500);
  }
  const lockOn = await page.evaluate(() => document.pointerLockElement !== null).catch(() => false);
  expect(Math.abs((cam1?.yaw ?? 0) - (cam0?.yaw ?? 0)), `mouse drag should rotate camera yaw (from ${cam0?.yaw} to ${cam1?.yaw}, pointerLock=${lockOn})`).toBeGreaterThan(0.05);

  // Boarding check starts next to the first garage car at (-17.5, -13):
  // on-foot displacement is proven above, and long walks are too slow and
  // oscillatory at ~1 FPS software rendering.
  const warpToCar = () => page.evaluate(() => window.__LC?.warp(-17.5, -9.5));
  await warpToCar();

  let boarded = false;
  for (let attempt = 0; attempt < 6 && !boarded; attempt++) {
    if (await page.locator('#menu').isVisible().catch(() => false)) {
      await page.keyboard.press('Escape');
      await page.waitForTimeout(300);
    }
    await page.keyboard.press('e');
    await page.waitForTimeout(700);
    boarded = await inCar(page);
    if (!boarded) await warpToCar();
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
    .toBeLessThan(10);
  await page.keyboard.up('s');

  // Exit is refused above 6 m/s and when every exit spot is blocked, so
  // creep the car a little between attempts until a spot frees up.
  let exited = false;
  for (let attempt = 0; attempt < 8 && !exited; attempt++) {
    await page.keyboard.press('e');
    await page.waitForTimeout(1500);
    exited = !(await inCar(page));
    if (exited) break;
    const creepKey = attempt % 2 ? 's' : 'w';
    await page.keyboard.down(creepKey);
    await page.waitForTimeout(900);
    await page.keyboard.up(creepKey);
    await page.keyboard.down('s');
    await page.waitForTimeout(700);
    await page.keyboard.up('s');
    await page.waitForTimeout(600);
  }
  expect(exited, 'E at low speed should exit the car (with positioning retries)').toBe(true);

  // Menu: Escape opens it, ПРОДОЛЖИТЬ closes it and unpauses the game.
  await page.keyboard.press('Escape');
  await expect(page.locator('#menu')).toBeVisible({ timeout: 15000 });
  await page.getByRole('button', { name: /ПРОДОЛЖИТЬ ИГРУ/ }).click();
  await expect(page.locator('#menu')).toBeHidden();
  const menuState = await page.evaluate(() => window.__LC?.state());
  expect(menuState?.paused, `game should be unpaused after menu close (state=${JSON.stringify(menuState)})`).toBe(false);

  // Mission: warp to the first mission start, press E, verify the mission
  // starts, lands in the save, and is restored after a fresh page load.
  const goal = await page.evaluate(() => window.__LC?.goal());
  expect(goal?.n, 'test hook must expose the first mission goal').toBeTruthy();
  await page.evaluate((g) => window.__LC?.warp(g.x, g.z), goal);
  await page.keyboard.press('e');
  await expect
    .poll(() => page.evaluate(() => window.__LC?.mission()?.name ?? null), { timeout: 15000, message: 'E at a mission start should accept the mission' })
    .toBe(goal.n);
  const savedMission = await page.evaluate(() => {
    try { return JSON.parse(localStorage.getItem('lastcity1') || 'null')?.mission?.name ?? null; } catch { return null; }
  });
  expect(savedMission, 'started mission must be persisted into the save').toBe(goal.n);

  await bootToCity(page);
  await expect
    .poll(() => page.evaluate(() => window.__LC?.mission()?.name ?? null), { timeout: 15000, message: 'mission should be restored from the save after a fresh load' })
    .toBe(goal.n);

  expect(errors, 'no uncaught page errors during the whole flow').toEqual([]);
  expect(consoleErrors, 'no console errors (resource-load noise filtered) during the whole flow').toEqual([]);
});

test('mobile portrait: touch layout, tap to start and joystick drag', async ({ browser }) => {
  const errors = [];
  const consoleErrors = [];
  const context = await browser.newContext({
    viewport: { width: 390, height: 844 },
    isMobile: true,
    hasTouch: true,
    deviceScaleFactor: 2,
    userAgent:
      'Mozilla/5.0 (Linux; Android 13; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.6778.33 Mobile Safari/537.36',
  });
  const page = await context.newPage();
  await hermetic(page, errors, consoleErrors);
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

  // Camera look: horizontal touch drag on the canvas (outside the joystick
  // and buttons) must rotate the view.
  const look0 = await page.evaluate(() => window.__LC?.player());
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: 300, y: 300, id: 2 }] });
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: 205, y: 300, id: 2 }] });
  await page.waitForTimeout(300);
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  let look1 = look0;
  const lookDeadline = Date.now() + 12000;
  while (Date.now() < lookDeadline) {
    look1 = await page.evaluate(() => window.__LC?.player());
    if (Math.abs((look1?.yaw ?? 0) - (look0?.yaw ?? 0)) > 0.05) break;
    await page.waitForTimeout(500);
  }
  expect(Math.abs((look1?.yaw ?? 0) - (look0?.yaw ?? 0)), `touch drag should rotate camera yaw (from ${look0?.yaw} to ${look1?.yaw})`).toBeGreaterThan(0.05);

  const shot = await page.screenshot();
  expect(shot.length, 'portrait scene screenshot should not be blank').toBeGreaterThan(8000);
  expect(errors, 'no uncaught page errors on mobile flow').toEqual([]);
  expect(consoleErrors, 'no console errors (resource-load noise filtered) on mobile flow').toEqual([]);
  await context.close();
});

test('startup diagnostics: blocked Three.js CDN shows an error instead of eternal loading', async ({ page }) => {
  await page.route('https://cdn.jsdelivr.net/**', (route) => route.abort());
  await page.route(/toolbenchdev\.com|tevy\.dev/, (route) => route.abort());
  await page.goto('/');
  await expect(page.locator('#load')).toContainText('Не удалось запустить LAST CITY', { timeout: 30000 });
  await expect(page.getByRole('button', { name: 'Перезагрузить игру' })).toBeVisible();
});

test('mission completion: delivery pays out, clears the save and stays cleared after reload', async ({ page }) => {
  const errors = [];
  const consoleErrors = [];
  await hermetic(page, errors, consoleErrors);
  await bootToCity(page);

  const goal = await page.evaluate(() => window.__LC?.goal());
  expect(goal?.n, 'test hook must expose the first mission goal').toBeTruthy();
  const money0 = await page.evaluate(() => window.__LC?.mission()?.money);
  expect(typeof money0, 'test hook must expose the balance').toBe('number');

  // Accept the mission on foot at its start point.
  await page.evaluate((g) => window.__LC?.warp(g.x, g.z), goal);
  await page.keyboard.press('e');
  await expect
    .poll(() => page.evaluate(() => window.__LC?.mission()?.name ?? null), { timeout: 20000, message: 'mission should start' })
    .toBe(goal.n);

  // Board the owned garage car next to the spawn plaza.
  const warpToCar = () => page.evaluate(() => window.__LC?.warp(-17.5, -9.5));
  await warpToCar();
  let boarded = false;
  for (let attempt = 0; attempt < 8 && !boarded; attempt++) {
    if (await page.locator('#menu').isVisible().catch(() => false)) {
      await page.keyboard.press('Escape');
      await page.waitForTimeout(300);
    }
    await page.keyboard.press('e');
    await page.waitForTimeout(800);
    boarded = await inCar(page);
    if (!boarded) await warpToCar();
  }
  expect(boarded, 'should board the owned car for the delivery').toBe(true);

  // Warp the car through every remaining mission point in order; each
  // arrival must register (remaining count drops) within a few frames.
  for (let guard = 0; guard < 6; guard++) {
    const state = await page.evaluate(() => window.__LC?.mission());
    if (!state?.name) break;
    const target = await page.evaluate(() => window.__LC?.next());
    expect(target, 'active mission must expose a next target').toBeTruthy();
    await page.evaluate((t) => window.__LC?.warp(t.x, t.z), target);
    await expect
      .poll(async () => (await page.evaluate(() => window.__LC?.mission()))?.left ?? -1, { timeout: 20000, message: 'mission point should register when the car arrives' })
      .toBeLessThan(state.left);
  }

  await expect
    .poll(() => page.evaluate(() => window.__LC?.mission()?.name ?? null), { timeout: 20000, message: 'mission should complete after the last point' })
    .toBeNull();
  const money1 = await page.evaluate(() => window.__LC?.mission()?.money);
  expect(money1, `delivery should pay out (money ${money0} -> ${money1})`).toBeGreaterThan(money0);
  const saved = await page.evaluate(() => { try { return JSON.parse(localStorage.getItem('lastcity1') || 'null'); } catch { return null; } });
  expect(saved?.mission ?? null, 'completed mission must be cleared from the save').toBeNull();
  expect(saved?.done?.[goal.n], 'completed mission must be recorded in save.done').toBe(true);

  await bootToCity(page);
  await expect
    .poll(() => page.evaluate(() => window.__LC?.mission()?.name ?? null), { timeout: 15000, message: 'completed mission must not be restored after reload' })
    .toBeNull();

  expect(errors, 'no uncaught page errors during mission completion').toEqual([]);
  expect(consoleErrors, 'no console errors during mission completion').toEqual([]);
});
