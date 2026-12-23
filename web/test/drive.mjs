// Opens web/preview.html in a headless browser and gives a test the hands of a person: mouse, wheel, keys. Used by the tests next to it.
import { createRequire } from 'node:module';
import { existsSync, mkdirSync } from 'node:fs';
import { fileURLToPath, pathToFileURL } from 'node:url';
export const root = fileURLToPath(new URL('../../', import.meta.url)), { chromium } = createRequire(import.meta.url)('playwright');
export async function open({ shots = root + 'out/web', width = 1360, height = 820, motion = 'reduce' } = {}) {
  mkdirSync(shots, { recursive: true }); const args = ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'];
  const browser = await chromium.launch({ args }).catch(() => chromium.launch({ channel: 'chrome', args })).catch(() => chromium.launch({ channel: 'msedge', args }));
  const page = await browser.newPage({ viewport: { width, height }, reducedMotion: motion, acceptDownloads: true }), errors = []; if (process.env.SLOW) await (await page.context().newCDPSession(page)).send('Emulation.setCPUThrottlingRate', { rate: +process.env.SLOW });
  page.on('pageerror', e => errors.push(e.message + ' ' + (e.stack ?? '').split('\n')[1])); page.on('console', m => m.type() === 'error' && errors.push(m.text())); page.on('request', r => /^https?:/.test(r.url()) && errors.push('network: ' + r.url()));
  await page.goto(pathToFileURL(root + 'web/preview.html').href); await page.waitForFunction(() => window.house?.table, null, { timeout: 20000 }).catch(() => { throw new Error('page did not start: ' + errors.slice(0, 4).join(' | ')); }); await page.evaluate(() => { house.noLock = true; });
  const h = {
    browser, page, errors, /** aims a head cannot reach: 70 degrees down, 80 up */ steep: [], shot: n => page.screenshot({ path: `${shots}/${n}.png` }), wait: ms => page.waitForTimeout(ms),
    frame: () => page.evaluate(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))), settle: () => page.waitForFunction(() => house.settled, null, { timeout: 60000 }),
    at: (x, y, z = 0) => page.evaluate(a => house.screen(...a), [x, y, z]), tag: () => page.evaluate(() => [...document.querySelectorAll('#tag > *')].map(e => e.textContent).filter(Boolean).join(' | ')),
    /// In the walking view the player aims by turning the head, as in VRChat on a desktop: the beam is the middle of the picture.
    async stand(x, y, lifted) { await page.evaluate(([x, y, l]) => { house.walker.x = x; house.walker.y = y; house.H.lifted = !!l; house.refresh(); }, [x, y, lifted]); },
    async head(x, y, z = 0, on = false) { await page.evaluate(([x, y, z]) => { const w = house.walker, dx = x - w.x, dy = y - w.y; w.yaw = Math.atan2(dy, dx); const p = Math.atan2(z - (house.H.lifted ? 7600 : 1600), Math.hypot(dx, dy)); w.pitch = Math.max(-1.2217, Math.min(1.3963, p)); return p === w.pitch ? 0 : Math.round(p * 57.3); }, [x, y, z]).then(p => { if (p && !on) h.steep.push(`${x / 1000} ${y / 1000} ${z / 1000}: ${p} degrees`); }); await page.mouse.move(width / 2 + (h.j = !h.j), height / 2); await h.frame(); return [width / 2, height / 2]; },
    async go(x, y, z) { if (await page.evaluate(() => house.V.S3.view === 'walk')) return h.head(x, y, z); const p = await h.at(x, y, z); if (!await page.evaluate(p => document.elementFromPoint(p[0], p[1])?.tagName === 'CANVAS', p)) throw new Error(`the point ${x} ${y} ${z ?? 0} lies under the bar or a panel, a person could not press there`); await page.mouse.move(p[0], p[1]); await h.frame(); return p; },
    async pull(x, y, z) { await h.go(x, y, z); await page.mouse.down(); await page.mouse.up(); await h.frame(); },
    /// Press at the first point, through the others, release; midway(tag) is told what the tag said before letting go.
    async drag(points, midway) { let p = await h.go(...points[0]); await page.mouse.down(); for (const q of points.slice(1)) { if (await page.evaluate(() => house.V.S3.view === 'walk')) { const f = points[points.indexOf(q) - 1]; for (const u of [0.25, 0.5, 0.75, 1]) await h.head(...[0, 1, 2].map(i => (f[i] ?? 0) + ((q[i] ?? 0) - (f[i] ?? 0)) * u), u < 1); continue; } const e = await h.at(...q); await page.mouse.move((p[0] + e[0]) / 2, (p[1] + e[1]) / 2); await h.frame(); await page.mouse.move(e[0], e[1]); await h.frame(); p = e; } if (midway) await midway(await h.tag()); await page.mouse.up(); await h.frame(); },
    async key(k) { await page.keyboard.press(k); await h.frame(); }, async scroll(n) { for (let i = 0; i < Math.abs(n); i++) { await page.mouse.wheel(0, n > 0 ? -100 : 100); await page.waitForTimeout(70); } await h.frame(); },
    state: () => page.evaluate(() => { const S = house.kernel.HBSchema, t = house.table, n = {}; for (let i = 0; i < t[0]; i++) { const o = 8 + i * 12, k = S.KindName(t[o + 1]); n[k] = (n[k] ?? 0) + 1; } return { n, floor: house.level, actions: house.actions, bytes: house.bytes().slice(0).join(), tool: house.tool, plan: house.plan }; }),
    walls: () => page.evaluate(() => { const t = house.table, l = []; for (let i = 0; i < t[0]; i++) { const o = 8 + i * 12; if (t[o + 1] === 2 && t[o + 2] === house.level) l.push([...t.slice(o + 3, o + 7), t[o + 9] ? 'outer' : 'inner'].join(' ')); } return l; }),
  }; return h;
}
