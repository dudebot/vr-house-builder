// Files, pictures, paper and memory: everything that takes a house in or out except the code for VRChat.
import * as K from '../kernel.js';
import { readLayout, writeLayout } from '../layout.js';
import { store, on, emit, open, adopt, openCode, toJson, levels, list, say, EMPTY } from './store.js';
import { example, hexagon } from '../node_modules/.samples.js'; // written by build.sh
import { el, icon, dialog, toast, area, length } from './ui.js';
import { floorArea, rooms } from './house.js';
import { levelName } from './catalog.js';
import { studio, oneBed } from './starters.js';
const { HBSchema: S, HBGeom } = K;

// ---------- a house as a tiny drawing ----------
/// Walls and openings of the lowest level as SVG text, for lists of houses.
export function drawing(t) {
  const level = HBGeom.LowestLevel(t), w = list(S.K_WALL, level, t), f = list(S.K_FLOOR, level, t).filter(r => !r.type); if (!w.length && !f.length) return '<svg viewBox="0 0 10 10" class="mini"><path class="mini-none" d="M2 2h6v6H2z" pathLength="12"/></svg>';
  let a = 1e9, b = 1e9, c = -1e9, d = -1e9; for (const r of [...w, ...f]) { a = Math.min(a, r.x0, r.x1); b = Math.min(b, r.y0, r.y1); c = Math.max(c, r.x0, r.x1); d = Math.max(d, r.y0, r.y1); } const m = 300, line = (x0, y0, x1, y1, cls, wide) => `<path class="${cls}" stroke-width="${wide}" d="M${x0} ${-y0}L${x1} ${-y1}"/>`; let s = '';
  for (const r of f) s += `<path class="mini-floor" d="M${r.x0} ${-r.y0}L${r.x1} ${-r.y0}L${r.x1 + r.skewRight} ${-r.y1}L${r.x0 + r.skewLeft} ${-r.y1}z"/>`; for (const r of w) s += line(r.x0, r.y0, r.x1, r.y1, 'mini-wall', Math.max(160, r.thickness));
  for (const o of list(S.K_OPENING, level, t)) { const q = w.find(r => r.id === o.wall); if (!q) continue; const len = Math.hypot(q.x1 - q.x0, q.y1 - q.y0), ux = (q.x1 - q.x0) / len, uy = (q.y1 - q.y0) / len, e = o.offset + o.width; s += line(q.x0 + ux * o.offset, q.y0 + uy * o.offset, q.x0 + ux * e, q.y0 + uy * e, o.type === S.OP_WINDOW ? 'mini-window' : 'mini-door', 190); }
  return `<svg class="mini" viewBox="${a - m} ${-d - m} ${c - a + 2 * m} ${d - b + 2 * m}" aria-hidden="true">${s}</svg>`;
}

// ---------- memory of this browser ----------
const KEY = 'house-builder.houses', KEEP = 8; let current = null, timer = 0;
export const recent = () => { try { return JSON.parse(localStorage.getItem(KEY)) ?? []; } catch { return []; } };
/// Keeps the open house. Empty ones are not worth keeping. When the browser is full the oldest go first.
export function remember() {
  clearTimeout(timer); timer = 0; if (!store.table || !current) return; const built = store.table[S.COUNT] > levels().length, l = recent().filter(h => h.id !== current); if (built) l.unshift({ id: current, name: store.name, at: Date.now(), json: compact() });
  l.length = Math.min(l.length, KEEP); for (;;) { try { localStorage.setItem(KEY, JSON.stringify(l)); emit('saved', built); return; } catch { if (l.length < 2) { emit('saved', false); return; } l.pop(); } }
}
const compact = () => JSON.stringify(JSON.parse(writeLayout(store.table, store.name)));
export function forget(id) { try { localStorage.setItem(KEY, JSON.stringify(recent().filter(h => h.id !== id))); } catch { /* nothing kept, nothing to forget */ } }
let next = null; const fresh = () => Date.now().toString(36) + Math.random().toString(36).slice(2, 6);
export function startMemory() { on('open', () => { current = next ?? fresh(); next = null; }); const later = () => { clearTimeout(timer); timer = setTimeout(remember, 500); }; on('doc', later); on('name', later); addEventListener('pagehide', remember); addEventListener('visibilitychange', () => { if (document.hidden && timer) remember(); }); }
export const flush = () => { if (timer) remember(); };
export function reopen(h) { flush(); next = h.id; try { open(h.json, h.name); } catch (e) { next = null; toast(`This house cannot be opened: ${e.message}`, { bad: true }); return false; } return true; }

// ---------- opening ----------
const named = (code, name) => { const why = openCode(code); if (why) return toast(why, { bad: true }); store.name = name; emit('name'); };
export const STARTS = [
  { id: 'empty', name: 'Empty plot', note: 'Draw everything yourself', table: () => readLayout(EMPTY).table, open: () => open(EMPTY) },
  { id: 'studio', name: 'Studio', note: 'One room and a bath', table: () => studio().table, open: () => adopt(studio().table, 'Studio') },
  { id: 'onebed', name: 'One bedroom', note: 'Living room, bedroom, bath', table: () => oneBed().table, open: () => adopt(oneBed().table, 'One bedroom') },
  { id: 'twostorey', name: 'Two storeys', note: 'A whole family house', code: example.code, open: () => named(example.code, 'Two-storey house') },
  { id: 'hexagon', name: 'Hexagon', note: 'Slanted walls on a hex grid', code: hexagon.code, open: () => named(hexagon.code, 'Hexagon house') },
];
const tableOf = s => { if (s.table) return s.table(); const t = K.HBStore.Create(2000, 0, 100); const c = K.HBCode ? K.HBCode.Read(s.code, t) : K.HBPack.Unpack(K.HBPack.FromText(s.code), t); return c ? readLayout(EMPTY).table : t; };
const ago = t => { const m = Math.round((Date.now() - t) / 60000); return m < 1 ? 'just now' : m < 60 ? `${m} min ago` : m < 1440 ? `${Math.round(m / 60)} h ago` : new Date(t).toLocaleDateString(); };
/// The way in: something to start from, or a house of before.
export function startDialog(pasteCode) {
  flush(); const old = recent().filter(h => h.id !== current), go = f => () => { d.close(); f(); emit('fit'); };
  const mini = t => el('span.plate', { innerHTML: drawing(t) }), cards = STARTS.map(s => { const b = el('button.start', { type: 'button', onclick: go(s.open) }, mini(tableOf(s)), el('b', null, s.name), el('small', null, s.note)); b.dataset.start = s.id; if (s.id === 'empty') b.autofocus = true; return b; });
  const past = old.map(h => { let t; try { t = readLayout(h.json).table; } catch { return null; } const li = el('li', null, el('button.start', { type: 'button', onclick: go(() => reopen(h)) }, mini(t), el('b', null, h.name || 'My house'), el('small', null, ago(h.at))), el('button.iconbtn', { type: 'button', title: 'Remove from this list', 'aria-label': `Remove ${h.name} from this list`, onclick: () => { forget(h.id); li.remove(); } }, icon('trash', 16))); return li; }).filter(Boolean);
  const d = dialog('Start a house', [el('div.starts', null, cards), past.length > 0 && el('section', null, el('h3', null, 'Recent on this computer'), el('ul.starts.past', null, past)), el('div.buttons', null, el('button.quiet', { type: 'button', onclick: () => { d.close(); pickFile(); } }, icon('open', 18), 'Open a file'), el('button.quiet', { type: 'button', onclick: () => { d.close(); pasteCode(); } }, icon('vr', 18), 'Paste from VRChat'))], { cls: 'startbox' }); return d;
}
export function openText(text, name) { flush(); if (text.trim().startsWith('{')) { try { open(text, name); emit('fit'); say('House opened.'); return true; } catch (e) { toast(`This file is not a house: ${e.message}`, { bad: true }); return false; } } const why = openCode(text); if (why) toast(why, { bad: true }); else { store.name = name; emit('name'); emit('fit'); } return !why; }
export async function openFile(f) { if (f.size > 5e6) return toast('This file is too big for a house.', { bad: true }); openText(await f.text(), f.name.replace(/\.\w+$/, '')); }
export function pickFile() { const i = el('input', { type: 'file', accept: '.json,.txt,application/json,text/plain' }); i.onchange = () => i.files[0] && openFile(i.files[0]); i.click(); }

// ---------- saving ----------
const fileName = end => `${(store.name || 'house').replace(/[^\p{L}\p{N} _-]+/gu, '').trim().replace(/\s+/g, '-').toLowerCase() || 'house'}${end}`;
export function save(blob, name) { const u = URL.createObjectURL(blob), a = el('a', { href: u, download: name }); document.body.append(a); a.click(); a.remove(); setTimeout(() => URL.revokeObjectURL(u), 20000); say(`Saved as ${name}.`); }
export const saveJson = () => save(new Blob([toJson()], { type: 'application/json' }), fileName('.json'));
const levelEnd = () => levels().length > 1 ? '-' + levelName(store.level).toLowerCase().replace(/\s+/g, '-') : '';
export function saveSvg(plan) { const s = plan.toSvg?.(); if (!s) return toast('The plan cannot make an SVG yet.', { bad: true }); save(new Blob([s], { type: 'image/svg+xml' }), fileName(levelEnd() + '.svg')); }
export async function savePng(plan, canvas) {
  const s = plan.toSvg?.(), put = b => b ? save(b, fileName(levelEnd() + '.png')) : toast('The picture could not be made.', { bad: true }); if (!s) return canvas.toBlob(put);
  try { const i = new Image(); i.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(s); await i.decode(); const k = 2400 / Math.max(i.width, i.height, 1), c = el('canvas', { width: Math.round(i.width * k), height: Math.round(i.height * k) }), x = c.getContext('2d'); x.fillStyle = '#fff'; x.fillRect(0, 0, c.width, c.height); x.drawImage(i, 0, 0, c.width, c.height); c.toBlob(put); } catch { canvas.toBlob(put); }
}
/// One sheet of paper for each floor, with a title block like on a drawing.
export function print(plan, canvas) {
  const was = store.level, all = levels(), box = document.getElementById('print'); box.replaceChildren(); let i = 0;
  try { for (const l of all) { store.level = l.id; const s = plan.toSvg?.(), r = rooms(l.id), n = (360 - store.table[S.NORTH]) % 360, pic = el('div.sheetplan'); if (s) pic.append(el('img', { src: 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(s), alt: '' })); else if (l.id === was) pic.append(el('img', { src: canvas.toDataURL(), alt: '' })); box.append(el('div.sheet', null, pic, el('footer', null, el('div', null, el('h1', null, store.name), el('p', null, levelName(l.id))), el('div', null, el('small', null, 'Rooms'), el('p', null, r.map(q => `${q.name} ${area(q.area)}`).join(', ') || 'None')), el('div', null, el('small', null, 'Floor area'), el('p', null, area(floorArea(l.id))), el('small', null, 'Room height'), el('p', null, length(l.height))), el('div', null, el('small', null, 'North'), el('span', { style: `display:inline-block;transform:rotate(${n}deg);font-size:18pt` }, '↑')), el('div', null, el('small', null, 'Date'), el('p', null, new Date().toLocaleDateString()), el('small', null, 'Sheet'), el('p', null, `${++i} of ${all.length}`))))); } }
  finally { store.level = was; } Promise.all([...box.querySelectorAll('img')].map(p => p.decode().catch(() => 0))).then(() => window.print());
}
