// The feng shui overlay in a browser: draws the samples (pictures in out/flow), and checks that the stream on the plan
// is the stream in the panel, that nothing goes through walls, and that a finding selects what it is about.
import { createRequire } from 'node:module'; import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'; import { fileURLToPath, pathToFileURL } from 'node:url';
const root = fileURLToPath(new URL('../../', import.meta.url)), need = createRequire(import.meta.url), { chromium } = need('playwright'), esbuild = need('esbuild'), out = root + 'out/flow'; mkdirSync(out, { recursive: true });
const js = esbuild.buildSync({ entryPoints: [root + 'web/test/flow-page.js'], bundle: true, format: 'esm', write: false }).outputFiles[0].text.replaceAll('</script', '<\\/script');
writeFileSync(out + '/page.html', `<!doctype html><meta charset="utf-8"><style>body{margin:0;display:grid;grid-template-columns:1fr 350px;height:100vh;background:#fff;color:#1d272d}canvas{width:100%;height:100vh}aside{padding:16px;overflow:auto;height:100vh;box-sizing:border-box}@media(prefers-color-scheme:dark){body{background:#20282d;color:#e6ecee}}</style><canvas></canvas><aside></aside><script type="module">${js}</script>`);
const browser = await chromium.launch().catch(() => chromium.launch({ channel: 'chrome' })).catch(() => chromium.launch({ channel: 'msedge' })); let bad = 0, good = 0; const check = (what, ok) => { if (ok) good++; else { bad++; console.log('WRONG ' + what); } };
async function look(name, sample, { level, dark, motion = 'no-preference', width = 1400, height = 860 } = {}) {
  const page = await browser.newPage({ viewport: { width, height }, colorScheme: dark ? 'dark' : 'light', reducedMotion: motion }); page.on('pageerror', e => check(`${name}: ${e.message}`, false)); page.on('console', m => m.type() === 'error' && check(`${name}: ${m.text()}`, false)); page.on('request', r => /^https?:/.test(r.url()) && check('network ' + r.url(), false));
  await page.goto(pathToFileURL(out + '/page.html').href); const json = readFileSync(root + `samples/${sample}.json`, 'utf8'), took = await page.evaluate(async j => { const t = performance.now(); await test.house(j); return performance.now() - t; }, json); if (level) await page.evaluate(l => test.goLevel(l), level); await page.waitForTimeout(1500); await page.screenshot({ path: `${out}/${name}.png` });
  const draw = await page.evaluate(() => { const t = performance.now(); for (let i = 0; i < 20; i++) test.plan(); return (performance.now() - t) / 20; }); console.log(`${name}: worked out in ${took.toFixed(0)} ms, a frame takes ${draw.toFixed(1)} ms`); return page;
}
const pages = await Promise.all([look('two-storey', 'two-storey'), look('two-storey-up', 'two-storey', { level: 50 }), look('bad-luck', 'bad-luck'), look('hexagon', 'hexagon'), look('still', 'two-storey', { motion: 'reduce' }), look('dark', 'bad-luck', { dark: true }), look('small', 'two-storey', { width: 760, height: 520 })]);
for (const page of pages.slice(0, 4)) {
  const r = await page.evaluate(() => {
    const { result: r, inside: I, K } = test, F = K.HBFlow, T = K.HBTopo, out = []; let leaks = 0, moved = 0;
    for (const o of r.fields.values()) {
      // what goes into every room over the edges of its cells is what the net says stays there or leaves by window and drain
      for (const n of r.nodes.filter(n => n.level === o.level && n.role !== T.CUT_OFF)) { let sum = 0; for (let i = 0; i < o.n; i++) for (const [j, f] of [[i + 1, o.u[i]], [i + o.nx, o.v[i]]]) { if (o.node[i] === n.n && o.node[j] !== n.n) sum -= f; if (o.node[j] === n.n && o.node[i] !== n.n) sum += f; } const gates = o.gates.filter(g => o.node[g.cells[0]] === n.n).reduce((a, g) => a + g.v, 0); if (Math.abs(sum + gates - n.stays) > 1e-9) out.push(`${n.name}: ${sum + gates} for ${n.stays}`); }
      I.seedParticles(o); for (let k = 0; k < 900; k++) { const was = o.parts.map(p => [I.cellOf(o, p.x, p.y), p.go, p.age]); I.move(o, 1 / 60); o.parts.forEach((p, k) => { if (p.go || was[k][1] || p.age < was[k][2]) return; moved++; const c = I.cellOf(o, p.x, p.y), i = was[k][0]; if (c === i) return; if (!o.node[c]) leaks++; else if (Math.abs(c - i) === 1 && !(o.right[Math.min(c, i)] > 0) || Math.abs(c - i) === o.nx && !(o.up[Math.min(c, i)] > 0)) leaks++; }); }
    }
    return { out, leaks, moved };
  });
  check('stream on the plan and in the net differ: ' + r.out.join('; '), !r.out.length); check(`${r.leaks} of ${r.moved} steps went through a wall`, r.leaks === 0 && r.moved > 10000);
}
const solid = await pages[0].evaluate(() => test.three()); check('3D: a sheet and lines on both floors, over the house: ' + JSON.stringify(solid), solid.length === 4 && solid.every(([, x0, x1, y, z0, z1]) => x0 > -1 && x1 < 13 && z0 > -10 && z1 < 1) && solid[3][3] > 2.7);
const page = pages[2]; await page.locator('.qi li button').first().click(); await page.waitForTimeout(300); const sel = await page.evaluate(() => [...test.store.sel]); check('a finding selects what it is about: ' + sel, sel.length === 2); await page.screenshot({ path: out + '/picked.png' });
await page.locator('.qi tbody tr').nth(4).click(); check('a room in the list opens its floor', await page.evaluate(() => test.store.level === 2)); await page.waitForTimeout(300); await page.screenshot({ path: out + '/room.png' });
const empty = await browser.newPage(); await empty.goto(pathToFileURL(out + '/page.html').href); const text = await empty.evaluate(async () => { const base = { format: 'vr-house-layout', version: 1, units: 'mm', name: 'x', grid: { kind: 'square', size: 50 }, levels: [{ id: 1, elevation: 0, height: 2440, floorDepth: 300 }] }; await test.house(base); return document.querySelector('aside').textContent; }); check('an empty plot says so: ' + text, text.startsWith('Nothing to judge'));
await browser.close(); console.log(`${bad ? 'WRONG' : 'ok   '} feng shui overlay: ${good} right, ${bad} wrong; pictures in out/flow`); process.exit(bad ? 1 : 0);
