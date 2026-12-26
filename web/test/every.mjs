// Every tool and every kind once: chosen by key, pointed at floor, wall, window and sofa, pressed, dragged. No page error, no silent press.
import { open, root } from './drive.mjs';
const h = await open({ shots: root + 'out/every' }); let bad = 0, n = 0; const check = (what, ok, more = '') => { n++; if (!ok) { bad++; console.log('WRONG', what, more); } };
const places = [['floor', 2200, 5000, 0], ['wall', 4500, 6500, 2300], ['outside', 6000, 11500, 0]];
const kinds = await h.page.evaluate(() => { const M = house.kernel.HBMenu; return Array.from({ length: M.TOOLS }, (_, t) => Array.from({ length: M.Kinds(t) }, (_, k) => M.KindName(t, k))); });
for (let t = 0; t < kinds.length; t++) for (let k = 0; k < kinds[t].length; k++) {
  if (['Save', 'Load', 'Example house', 'Empty plot', 'Who builds'].includes(kinds[t][k])) continue; await h.page.evaluate(([t, k]) => { house.load(house.start); house.H.tool = t; house.H.kinds[t] = k; house.refresh(); }, [t, k]).catch(async () => { });
  for (const [where, ...p] of places) {
    const name = `${kinds[t][k]} on ${where}`, e0 = h.errors.length, s0 = await h.state(), a0 = await h.page.evaluate(() => house.H.said); await h.go(...p); const before = await h.tag(); check(name + ': hover says something', before.length > 1); await h.page.mouse.down(); await h.page.mouse.up(); await h.frame(); const s1 = await h.state(), after = await h.tag(), a1 = await h.page.evaluate(() => house.H.said);
    check(name + ': a press does something or says why', (/✓/.test(after) ? s1.bytes !== s0.bytes : s1.bytes !== s0.bytes || after !== before || a1 > a0), `"${before}" then "${after}"`); await h.key('Escape'); await h.drag([p, [p[0] + 900, p[1] + 900, p[2]]]); await h.key('Escape'); check(name + ': no page error', h.errors.length === e0, h.errors.at(-1));
  }
}
for (let i = 1; i <= 8; i++) { await h.key(String(i)); check('key ' + i, (await h.state()).tool[0] === i - 1); await h.key('e'); await h.key('q'); await h.key('Shift+' + i); }
await h.key('1'); const seen = []; for (let i = 0; i < 8; i++) { await h.scroll(1); await h.wait(80); seen.push((await h.state()).tool[0]); } check('wheel inward goes round', seen.join() === '1,2,3,4,5,6,7,0', seen.join());
check('no page errors', !h.errors.length, h.errors[0]); console.log(`${n - bad} of ${n} right`); await h.browser.close(); process.exit(bad ? 1 : 0);
