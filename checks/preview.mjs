// Opens web/preview.html in headless Chromium and uses it the way a person would: mouse and keyboard.
// Three parts run side by side, each on a fresh page. Prints what happened after each step, saves screenshots to docs/screenshots and the edited house to out/.
import { createRequire } from 'node:module';
import { existsSync, mkdirSync, readdirSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
const root = new URL('..', import.meta.url).pathname, { chromium } = createRequire(root + 'web/')('playwright');
const cache = homedir() + '/.cache/ms-playwright', shell = existsSync(cache) && readdirSync(cache).filter(d => d.startsWith('chromium_headless_shell-')).map(d => `${cache}/${d}/chrome-headless-shell-linux64/chrome-headless-shell`).find(existsSync);
// A machine set up for one GPU vendor can hide Chromium's software renderer; undo that for this process only.
const { VK_LOADER_DRIVERS_SELECT, ...env } = process.env;
const browser = await chromium.launch({ executablePath: shell || undefined, env, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
mkdirSync(root + 'docs/screenshots', { recursive: true }); mkdirSync(root + 'out', { recursive: true });
let bad = 0;
async function part(title, run) {
  const lines = [];
  const page = await browser.newPage({ viewport: { width: 1360, height: 820 }, acceptDownloads: true, reducedMotion: title === 'looking' ? 'no-preference' : 'reduce' });
  const errors = []; page.on('pageerror', e => errors.push(e.message)); page.on('console', m => m.type() === 'error' && errors.push(m.text())); page.on('request', r => /^https?:/.test(r.url()) && errors.push('network: ' + r.url()));
  const check = (what, ok, more = '') => { lines.push(`${ok ? 'ok   ' : 'WRONG'} ${what} ${more}`); if (!ok) bad++; };
  const shot = n => page.screenshot({ path: `${root}docs/screenshots/${n}.png` });
  const settle = async () => { await page.waitForTimeout(120); await page.waitForFunction(() => house.settled, null, { timeout: 60000 }); };
  const state = () => page.evaluate(() => ({ n: house.table[0], sum: house.bytes().join(), m: [...house.flow.m], walls: [...Array(house.table[0]).keys()].map(i => 8 + i * 12).filter(o => house.table[o + 1] === 2).length }));
  const at = (x, y, z) => page.evaluate(([x, y, z]) => house.screen(x, y, z), [x, y, z ?? 0]);
  const go = async (x, y, z) => { const p = await at(x, y, z); await page.mouse.move(p[0] + 3, p[1] + 2); await page.mouse.move(...p); return p; };
  const click = async (x, y, z) => { await page.mouse.click(...await go(x, y, z)); await page.waitForTimeout(60); };
  const tool = n => page.click(`#tools button:text-is("${n}")`), say = () => page.textContent('#say');
  await page.goto('file://' + root + 'web/preview.html'); await settle().catch(e => { throw new Error('page errors: ' + errors.slice(0, 5).join(' | ')); });
  try { await run({ page, check, shot, settle, state, at, go, click, tool, say }); } catch (e) { check('part finished', false, e.message.slice(0, 300)); }
  check('no page errors and nothing fetched', errors.length === 0, errors.slice(0, 3).join(' | '));
  console.log('== ' + title + '\n' + lines.join('\n'));
}

await Promise.all([
part('looking', async ({ page, check, shot, settle, state }) => {
  const a = await state(); check('sample house loads', a.n > 200, `${a.n} objects, ${a.m[13]} cells reached, ${a.m[15]} dead, ${a.m[16]} rushing`); await shot('1-flow');
  await page.click('button:text-is("X-ray: wires and pipes")'); await page.waitForTimeout(400); await shot('2-xray');
  await page.click('button:text-is("X-ray: studs")'); await page.click('button:text-is("Flow")'); await page.waitForTimeout(400); await shot('3-xray-studs');
  await page.click('button:text-is("X-ray: studs")'); await page.click('button:text-is("X-ray: wires and pipes")'); await page.click('button:text-is("Flow")');
  await page.click('#levels button:text-is("2")'); await settle(); await shot('4-upstairs'); await page.click('#levels button:text-is("1")'); await settle();
  await page.selectOption('#sample', 'Hexagon cabin'); await settle(); await page.waitForTimeout(300); await shot('11-hexagon'); const h = await state(); check('hexagon cabin', h.m[14] === 0, `${h.m[13]} cells reached, none sealed`);
}),
part('editing', async ({ page, check, shot, settle, state, at, go, click, tool, say }) => {
  let a;
  // a wall right across the open living room, by hand, in plan view
  await page.click('#vtop'); await page.waitForTimeout(300); a = await state(); await shot('5-plan');
  await tool('Wall'); await click(0, 4500); await go(3000, 4530); await page.waitForTimeout(150); await shot('6-placing-a-wall'); await click(4800, 4530); await page.keyboard.press('Escape'); await settle();
  let b = await state(); check('wall placed with two clicks', b.walls === a.walls + 1, `${a.walls} to ${b.walls} walls`); check('it blocks the flow', b.m[15] !== a.m[15], `dead cells ${a.m[15]} to ${b.m[15]}`); await shot('7-wall-placed');
  await tool('Door or window'); await click(2400, 4500, 1000); await settle(); let c = await state(); check('door put in it', c.n === b.n + 1, `dead cells now ${c.m[15]}`);
  await tool('Remove'); await click(900, 4500, 2400); await settle(); let d = await state(); check('removing the wall takes the door along', d.walls === a.walls && d.n === a.n, `"${await say()}"`); await shot('8-wall-removed');
  await page.click('#undo'); await settle(); let e = await state(); check('undo brings both back', e.n === c.n && e.sum.split(',').slice(18).join() === c.sum.split(',').slice(18).join()); await page.click('#redo'); await settle();
  // drag the wall between the hall and the study; flow must keep up while the button is down
  await tool('Move a wall'); const p = await go(7000, 4000, 2400), q = await at(7600, 4000, 2400); await page.mouse.down(); const seen = new Set();
  for (let i = 1; i <= 12; i++) { await page.mouse.move(p[0] + (q[0] - p[0]) * i / 12, p[1]); await page.waitForTimeout(90); seen.add(await page.evaluate(() => house.flow.speed.reduce((s, v) => s + v, 0))); }
  await shot('9-dragging-a-wall'); await page.mouse.up(); await settle(); let f = await state(); check('dragging a wall updates the flow on the way', seen.size >= 5, `${seen.size} different flows in 12 mouse moves`); check('the drag is one edit', f.sum !== d.sum);
  await page.click('#undo'); await settle(); check('one undo takes the whole drag back', (await state()).sum.split(',').slice(18).join() === d.sum.split(',').slice(18).join());
}),
part('from nothing', async ({ page, check, shot, settle, state, go, click, tool, say }) => {
  // a house from nothing
  await page.selectOption('#sample', 'Empty plot'); await page.waitForTimeout(300); await page.click('#vtop');
  await tool('Floor'); await click(-3000, -2000); await click(3000, 2000);
  await tool('Wall'); await page.selectOption('#opt', '1'); for (const [x, y] of [[-3000, -2000], [3000, -2000], [3000, 2000], [-3000, 2000], [-3000, -2000]]) await click(x, y);
  await tool('Door or window'); await page.selectOption('#opt', '1'); await click(0, -2000, 1000); await page.selectOption('#opt', '3'); await click(0, 2000, 1000); await click(-3000, 0, 1000);
  await tool('Furniture'); await click(2000, 900); await settle(); let g = await state(); check('house from an empty plot', g.walls === 4 && g.m[11] === 1 && g.m[12] === 2, `${g.n} objects, sources ${g.m[11]}, ways out ${g.m[12]}, "${(await page.textContent('#command')).trim()}"`); 
  // a second level with a floor, then a stair up to it: the hole must come along, and both can be removed
  await page.click('#levels button:text-is("Add")'); await page.click('#vtop'); await tool('Floor'); await click(-3000, -2000); await click(3000, 2000); await page.click('#levels button:text-is("1")'); await page.waitForTimeout(100);
  const s0 = await state(); await page.selectOption('#opt', '2'); await click(-2000, 1200); await settle(); const s1 = await state(); check('stair with its hole in one click', s1.n === s0.n + 2);
  await page.click('#levels button:text-is("2")'); await settle(); const up = await state(); check('flow arrives upstairs by the stair', up.m[11] === 1 && up.m[13] > 0, `${up.m[13]} cells reached`);
  await tool('Remove'); await click(-300, 1200); const s2 = await state(); check('a hole in the floor can be removed', s2.n === s1.n - 1, `"${await say()}"`); await page.click('#undo'); await page.click('#undo'); await page.click('#levels button:text-is("1")'); await settle(); g = await state();
  await tool('Wire or pipe'); await page.selectOption('#opt', '1'); await click(-2500, 0); await click(-1000, 0); await click(-1000, 1200); await page.keyboard.press('Escape'); const w = await state(); check('pipe drawn through three points', w.n === g.n + 2);
  await page.click('#v3d'); await page.click('button:text-is("X-ray: wires and pipes")'); await tool('Look around'); await page.waitForTimeout(300); await shot('10-from-scratch');
  const [dl] = await Promise.all([page.waitForEvent('download'), page.click('#save')]); await dl.saveAs(root + 'out/from-browser.json');
}),
]);
await browser.close(); process.exit(bad ? 1 : 0);
