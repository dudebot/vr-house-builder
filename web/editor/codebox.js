// The code that carries a house into VRChat and back: copy, check, paste. The field and buttons it names are on the board in the world (HouseBuilderScene.Board).
import * as K from '../kernel.js';
import { CAPACITY } from '../layout.js';
import { store, at, toCode, openCode, levels, list, say } from './store.js';
import { el, icon, dialog, toast, area } from './ui.js';
import { floorArea, many } from './house.js';
import { drawing } from './files.js';
const { HBSchema: S, HBStore, HBPack, HBRules } = K;

/// Copies text. Pages opened as a file may be refused the clipboard, then the old way is tried.
export async function copyText(text) {
  try { await navigator.clipboard.writeText(text); return true; } catch { /* the old way below */ }
  const host = document.querySelector('dialog[open]') ?? document.body, a = el('textarea', { value: text, readOnly: true, style: 'position:fixed;opacity:0;top:0' }), back = document.activeElement; host.append(a); a.select(); let ok = false; try { ok = document.execCommand('copy'); } catch { ok = false; } a.remove(); back?.focus?.(); return ok;
}
/// Reads a code without opening it: { table } or { why }.
export function readCode(text) {
  const s = text.trim(); if (!s) return { why: 'Paste a code first.' }; if (s.startsWith('{')) return { why: 'This looks like a house file, not a code. Use House, Open file.' };
  if (/^https?:/i.test(s)) return { why: 'This is a web address. Open it and copy the code itself.' };
  try {
    const t = HBStore.Create(CAPACITY, 0, 100), code = K.HBCode ? K.HBCode.Read(s, t) : HBPack.Unpack(HBPack.FromText(s), t); if (code === HBPack.TOO_BIG) return { why: 'This house has too many parts for this page.' }; if (code === HBPack.BAD_VERSION) return { why: 'This code comes from another version of the world or this page.' };
    if (code) return { why: s.length < 40 ? 'Too short to be a house code. Copy all of it.' : 'This is not a complete house code. A part is missing or was changed. Copy all of it again.' }; if (!HBRules.CheckAll(t)) return { why: 'The code is complete, but the house in it breaks the building rules.' }; return { table: t };
  } catch { return { why: 'This is not a house code.' }; }
}
/// Records of a house without their numbers, to compare two. Lines that are drawn again do not count unless all is set.
function print(t, all) { const out = []; for (let i = 0; i < t[S.COUNT]; i++) { const r = at(HBStore.At(i), t); if (r.auto && !all) continue; const { id, level, auto, ...rest } = r; if (rest.kind === S.K_OPENING) { const w = at(HBStore.Find(t, r.wall), t); rest.wall = [w.x0, w.y0, w.x1, w.y1].join(); } rest.on = level ? t[HBStore.Find(t, level) + S.LV_ELEV] : ''; out.push(Object.values(rest).join()); } return out.sort().join('\n'); }
/// Writes the code and reads it back: { code, ok, why }.
export function checkedCode(exact = false) { const code = toCode(exact), back = readCode(code); if (back.why) return { code, ok: false, why: back.why }; const ok = print(store.table, exact) === print(back.table, exact); return { code, ok, why: ok ? '' : 'The house in the code differs from this one.' }; }
const summary = t => { let l = 0, a = 0; for (const v of levels(t)) l++; const n = k => list(k, 0, t).length; for (const f of list(S.K_FLOOR, 0, t)) a += (f.type ? -1 : 1) * (f.x1 - f.x0) * (f.y1 - f.y0); return [many(l, 'floor'), area(a), many(n(S.K_WALL), 'wall'), many(n(S.K_OPENING), 'opening'), many(n(S.K_FURNITURE), 'piece')].join(' · '); };

export async function copyForVRChat() {
  let exact = false, now = checkedCode(); const copied = now.ok && await copyText(now.code), box = el('textarea.code', { readOnly: true, rows: 4, 'aria-label': 'House code', spellcheck: false }), facts = el('p.codefacts', { 'aria-live': 'polite' }), again = el('button.primary', { type: 'button' }), autos = [S.K_ELECTRICAL, S.K_PLUMBING, S.K_FURNITURE].some(k => list(k, 0).some(r => r.auto));
  const fill = done => { box.value = now.code; again.replaceChildren(icon(done ? 'check' : 'copy', 18), done ? 'Copied' : 'Copy the code'); facts.className = 'codefacts ' + (now.ok ? 'ok' : 'bad'); facts.replaceChildren(icon(now.ok ? 'check' : 'warn', 18), now.ok ? `${now.code.length.toLocaleString('en')} characters. Read back and compared: nothing is lost.` : now.why); };
  again.onclick = async () => { if (await copyText(now.code)) { fill(true); say('House code copied.'); } else { box.select(); toast('The browser refused. The code is marked: press Ctrl+C.', { bad: true }); } }; box.onfocus = () => box.select();
  const lines = el('input', { type: 'checkbox', onchange: async () => { exact = lines.checked; now = checkedCode(exact); fill(await copyText(now.code)); } });
  const step = (n, t, s) => el('li', null, el('b', null, t), el('span', null, s));
  dialog('Copy for VRChat', [facts, box, el('div.buttons', null, again, (autos || store.table[S.WANTS] > 0) && el('label.check', null, lines, el('span', null, 'Exact wiring lines', el('small', null, 'Longer code. Without it the world draws the wiring and pipes again by itself.')))),
    el('ol.steps', null, step(1, 'Go to the board', 'In the world, the white board beside the way in. You need a keyboard.'), step(2, 'Paste into "House code"', 'Click the field and press Ctrl+V.'), step(3, 'Press "Load code"', 'Your house replaces what stands there, for everyone in the room.')), el('p.fact', null, 'To bring changes back, press "Show code" on the board, copy it, and paste it here.')], { cls: 'codebox' }); fill(copied); if (copied) say('House code copied.');
}
/// The other way: from the world to this page.
export function pasteFromVRChat(text = '') {
  const box = el('textarea.code', { rows: 5, value: text, placeholder: 'Paste the code here', 'aria-label': 'House code from VRChat', spellcheck: false }), note = el('div.found', { 'aria-live': 'polite' }), go = el('button.primary', { type: 'button', disabled: true }, 'Open this house'); let good = '';
  const look = () => { good = ''; const s = box.value; if (!s.trim()) { note.replaceChildren(); go.disabled = true; return; } const r = readCode(s); go.disabled = !r.table; box.classList.toggle('wrong', !r.table); if (r.table) { good = s; note.replaceChildren(el('div.preview', { innerHTML: drawing(r.table) }), el('p.codefacts.ok', null, icon('check', 18), summary(r.table))); } else note.replaceChildren(el('p.codefacts.bad', null, icon('warn', 18), r.why)); };
  box.oninput = look; go.onclick = () => { const why = openCode(good); if (why) return toast(why, { bad: true }); d.close(); say('House opened. The one before is under House, Recent.'); };
  const d = dialog('Paste from VRChat', [el('p', null, 'On the board in the world press "Show code", click the field, then Ctrl+A and Ctrl+C.'), box, note, el('div.buttons', null, go)], { cls: 'codebox' }); look(); box.focus(); return d;
}
/// Whether pasted text could be meant as a house code: long and without spaces inside its lines.
export const looksLikeCode = s => { s = s.trim(); return s.length >= 24 && /^[\w\-+/=.~!*:$]+(\s*[\r\n]+\s*[\w\-+/=.~!*:$]+)*$/.test(s) && !/^https?:/.test(s); };
