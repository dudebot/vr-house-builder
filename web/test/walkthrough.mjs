// Plays the `steps` blocks of docs/WALKTHROUGH.md in the preview with real mouse and keys, counts the actions and says where it went wrong.
// node web/test/walkthrough.mjs [sets] [DOC] : `sets` plays the version with room sets. Pictures go to out/walkthrough.
import { readFileSync, writeFileSync } from 'node:fs';
import { open, root } from './drive.mjs';
const sets = process.argv.includes('sets'), doc = readFileSync(process.argv.find(a => a.endsWith('.md')) ?? root + 'docs/WALKTHROUGH.md', 'utf8').replaceAll('\r', '');
const blocks = [...doc.matchAll(/```steps(-continued)?\n([\s\S]*?)```/g)].map(m => ({ more: !!m[1], lines: m[2].split('\n').filter(l => !/^\s*vr:/.test(l)).map(l => l.replace(/^\s*desktop:\s*/, '')) })), first = blocks.find(b => !b.more).lines, cont = blocks.find(b => b.more)?.lines ?? [];
let lines = first; if (sets) { const at = first.findIndex(l => l.startsWith('section Furniture')); lines = [...first.slice(0, at), ...cont]; }
const h = await open({ shots: root + 'out/walkthrough' + (sets ? '-sets' : '') }), mm = v => Math.round(+v * 1000), KEYS = { PageUp: 'PageUp', PageDown: 'PageDown', LeftShift: 'Shift', Backspace: 'Backspace' }, name = k => KEYS[k] ?? (k.startsWith('Alpha') ? k.slice(5) : k.toLowerCase());
await h.key('v'); // the list starts in the example house, as a visitor does
 await h.page.evaluate(() => { house.actions = 0; }); const t0 = Date.now(); let bad = 0, n = 0, section = '', shot = 0, want = 0; const took = [];
const count = s => h.page.evaluate(() => { const S = house.kernel.HBSchema, t = house.table, r = {}; for (let i = 0; i < t[0]; i++) { const k = S.KindName(t[8 + i * 12 + 1]); r[k] = (r[k] ?? 0) + 1; } return r; });
for (const raw of lines) {
  const [cmd, note = ''] = raw.split('#').map(s => s.trim()); if (!cmd) continue; const [w, ...a] = cmd.split(/\s+/); let mid = ''; const before = await count();
  if (w === 'section') { if (section) await h.shot(String(++shot).padStart(2, '0') + '-' + section.replace(/\W+/g, '-').toLowerCase()); section = a.join(' '); console.log('\n' + section); continue; }
  if (w === 'stand' || w === 'walk') { await h.stand(mm(a[0]), mm(a[1]), await h.page.evaluate(() => house.H.lifted)); continue; }
  if (w === 'look') { await h.head(...a.map(mm)); mid = await h.tag(); console.log(`       look  ${mid}`); continue; }
  if (w === 'wait') { await h.wait(1000 * a[0]); continue; }
  if (w === 'expect') { const v = await count(), k = { openings: 'openings', walls: 'walls', furniture: 'furniture', floors: 'floors', stairs: 'stairs', level: 'levels' }[a[0]] ?? a[0], got = v[k] ?? 0; if (got !== +a[1]) { bad++; console.log(`WRONG  expected ${a[1]} ${a[0]}, have ${got}`); } continue; }
  n++; want++; const s = Date.now();
  if (w === 'key') await h.key(name(a[0])); else if (w === 'keys') { for (let i = 0; i < +a[1]; i++) await h.key(name(a[0])); } else if (w === 'scroll') await h.scroll(+a[0]);
  else if (w === 'pull') { await h.go(...a.map(mm)); await h.wait(20); mid = await h.tag(); await h.page.mouse.down(); await h.page.mouse.up(); await h.frame(); }
  else if (w === 'drag') { const pts = a.join(' ').split('>').map(p => p.trim().split(/\s+/).map(mm)); await h.drag(pts, async t => { mid = t; }); } else { console.log('?', cmd); bad++; }
  for (const p of new Set(h.steep.splice(0))) { bad++; console.log(`WRONG  step ${n} looks too steep at ${p}`); }
  took.push(Date.now() - s); const v = await count(), diff = Object.keys({ ...before, ...v }).filter(k => (v[k] ?? 0) !== (before[k] ?? 0)).map(k => `${k} ${(v[k] ?? 0) - (before[k] ?? 0) > 0 ? '+' : ''}${(v[k] ?? 0) - (before[k] ?? 0)}`).join(', '), after = await h.tag(), idle = (w === 'pull' || w === 'drag') && !diff && !/move|slide/i.test(mid); if (idle) bad++;
  console.log(`${idle ? 'NOTHING' : '       '}${String(n).padStart(3)} ${cmd.padEnd(34)} ${w.startsWith('key') || w === 'scroll' ? after : mid}${diff ? '  => ' + diff : ''}${idle ? '  => ' + after : ''}   # ${note}`);
}
await h.shot(String(++shot).padStart(2, '0') + '-' + section.replace(/\W+/g, '-').toLowerCase()); await h.key('b'); await h.page.evaluate(() => { house.H.lifted = false; }); await h.page.click('#views [data-v="3d"]'); await h.page.click('#fit'); await h.wait(400); await h.shot('99-whole-house');
for (const l of await h.page.evaluate(() => { const S = house.kernel.HBSchema, t = house.table, l = []; for (let i = 0; i < t[0]; i++) if (t[8 + i * 12 + 1] === S.K_LEVEL) l.push(t[8 + i * 12]); return l; })) { // what feng shui says about the finished house
  await h.page.evaluate(l => { house.H.level = l; house.changed(); }, l); await h.settle(); for (const f of await h.page.evaluate(() => house.H.found.map(f => [f.sev, f.text]))) { if (f[0] >= 2) bad++; console.log(`${f[0] >= 2 ? 'WRONG ' : '      '} feng shui, floor ${l}: ${f[1]} (${['', 'minor', 'worth fixing', 'serious'][f[0]]})`); }
}
writeFileSync(root + 'out/walkthrough' + (sets ? '-sets' : '') + '.json', await h.page.evaluate(() => house.json()));
console.log(`\n${await h.page.evaluate(() => house.actions - 1)} actions counted by the page, ${want} steps in the text, ${bad} problems, ${((Date.now() - t0) / 1000).toFixed(0)} s, slowest step ${Math.max(...took)} ms`); if (h.errors.length) { console.log('PAGE ERRORS', h.errors.slice(0, 5)); bad++; }
await h.browser.close(); process.exit(bad ? 1 : 0);
