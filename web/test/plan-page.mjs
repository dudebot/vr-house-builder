// A bare page with nothing but the plan on it, for plan.mjs and for looking at pictures. Everything it needs is packed in, nothing is fetched.
import { createRequire } from 'node:module';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath, pathToFileURL } from 'node:url';
const web = fileURLToPath(new URL('../', import.meta.url)), need = createRequire(import.meta.url); export const root = web + '../';
export async function open({ width = 1280, height = 860, dark = false, dpr = 1, touch = false, sample = 'two-storey' } = {}) {
  const code = `import * as K from './editor/../kernel.js'; import * as store from './editor/store.js'; import { createPlan, rooms } from './editor/plan.js'; import { cached } from './editor/plan/graph.js';
    window.T = { K, ...store, rooms, said: [], menus: [], options: {} }; store.on('say', m => T.said.push(m)); store.on('menu', m => T.menus.push(m)); store.open(window.SAMPLE); addEventListener('keydown', e => { if (T.plan.key(e)) return; if (e.key === 'Escape' && !T.plan.cancel()) T.setTool('select'); if (e.key === 'r' && T.store.tool.name === 'furniture') { const { name, ...rest } = T.store.tool; T.setTool(name, { ...rest, rot: ((rest.rot ?? 270) - 90 + 360) % 360 }); } }); T.plan = createPlan(document.querySelector('canvas'), { overlay: () => T.options.overlay ?? null });`;
  const out = await need('esbuild').build({ stdin: { contents: code, resolveDir: web }, bundle: true, format: 'iife', write: false, logLevel: 'error' }), file = web + `node_modules/.plan-test${process.pid}${dark ? 'd' : ''}${touch ? 't' : ''}.html`;
  writeFileSync(file, `<!doctype html><meta charset="utf-8"><style>html, body { margin: 0; height: 100%; color-scheme: light dark } canvas { display: block; width: 100%; height: 100% }</style><canvas></canvas><script>window.SAMPLE = ${readFileSync(`${root}samples/${sample}.json`, 'utf8')}</script><script>${out.outputFiles[0].text.replaceAll('</script', '<\\/script')}</script>`);
  const { chromium } = need('playwright'), browser = await chromium.launch().catch(() => chromium.launch({ channel: 'chrome' })).catch(() => chromium.launch({ channel: 'msedge' }));
  const context = await browser.newContext({ viewport: { width, height }, deviceScaleFactor: dpr, colorScheme: dark ? 'dark' : 'light', reducedMotion: 'reduce', hasTouch: touch }), page = await context.newPage(), errors = [];
  page.on('pageerror', e => errors.push(e.stack ?? e.message)); page.on('console', m => m.type() === 'error' && errors.push(m.text())); page.on('request', r => /^https?:/.test(r.url()) && errors.push('network: ' + r.url()));
  await page.goto(pathToFileURL(file).href); mkdirSync(root + 'out/plan', { recursive: true });
  const h = {
    page, errors, close: async () => { await browser.close(); const { rmSync } = await import('node:fs'); rmSync(file, { force: true }); },
    frame: () => page.evaluate(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))), shot: n => h.frame().then(() => page.screenshot({ path: `${root}out/plan/${n}.png` })),
    at: (x, y) => page.evaluate(([x, y]) => T.plan.toScreen(x, y), [x, y]),
    async to(x, y) { const q = await h.at(x, y); await page.mouse.move(...q); await h.frame(); return q; },
    async click(x, y, o) { await h.to(x, y); await page.mouse.down(o); await page.mouse.up(o); await h.frame(); },
    /// Press at the first point of the plan, through the others, release. mid runs before letting go.
    async drag(points, mid) { await h.to(...points[0]); await page.mouse.down(); let from = points[0]; for (const q of points.slice(1)) { for (const k of [0.3, 0.7, 1]) await h.to(from[0] + (q[0] - from[0]) * k, from[1] + (q[1] - from[1]) * k); from = q; } if (mid) await mid(); await page.mouse.up(); await h.frame(); },
    house: () => page.evaluate(() => T.toJson()), rec: id => page.evaluate(id => T.rec(id), id), sel: () => page.evaluate(() => [...T.store.sel]), count: () => page.evaluate(() => T.store.table[0]),
    list: (kind, level) => page.evaluate(([k, l]) => T.list(T.K.HBSchema[k], l), [kind, level]), tool: (n, w) => page.evaluate(([n, w]) => T.setTool(n, w), [n, w]).then(() => h.frame()), load: name => page.evaluate(j => { T.open(j); T.setTool('select'); }, readFileSync(`${root}samples/${name}.json`, 'utf8')).then(() => h.frame()),
  }; await h.frame(); return h;
}
