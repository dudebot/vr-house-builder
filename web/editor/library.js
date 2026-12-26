// The catalogue at the left: search, groups, looks and sizes. Click a piece and then the plan, or drag it over.
import * as K from '../kernel.js';
import { store, on, setTool, emit } from './store.js';
import { el, icon, footprint } from './ui.js';
import { picture } from './thumbs.js';
import { search, groupCount, groupName, typesIn, nameOfType, styles, presets } from './catalog.js';

const chosen = new Map(); // look and size last taken of each type
const variant = type => { const c = chosen.get(type) ?? { style: 0, preset: 0 }, all = presets(type), p = all.find(p => p.preset === c.preset) ?? all[0]; return { type, style: c.style, width: p.width, depth: p.depth, height: p.height }; };
let root, body, field, only = -1, dragging = null; const cards = new Map();

/// drop(what, clientX, clientY) puts a dragged piece down; scale() gives pixels for a mm on the plan.
export function createLibrary(element, { drop, scale }) {
  root = element; field = el('input', { type: 'search', placeholder: 'Search 50 pieces'.replace('50', K.HBSchema.FURNITURE_TYPES), 'aria-label': 'Search furniture', autocomplete: 'off', spellcheck: false });
  field.oninput = fill; field.onkeydown = e => { e.stopPropagation(); if (e.key === 'Escape') { if (field.value) { field.value = ''; fill(); } else field.blur(); } if (e.key === 'Enter' || e.key === 'ArrowDown') { const b = body.querySelector('.card > button'); if (b) { e.preventDefault(); b.focus(); if (e.key === 'Enter') b.click(); } } };
  const groups = el('select', { 'aria-label': 'Group', onchange: e => { only = +e.target.value; fill(); body.scrollTop = 0; } }, el('option', { value: -1 }, 'All groups'), Array.from({ length: groupCount }, (_, i) => el('option', { value: i }, groupName(i))));
  body = el('div.cards', { id: 'cards' }); root.replaceChildren(el('div.panelhead', null, el('h2', null, 'Furniture'), el('button.iconbtn.closer', { type: 'button', title: 'Close the library', 'aria-label': 'Close the library', onclick: () => emit('library', false) }, icon('close', 18))), el('div.finder', null, el('label.search', null, icon('search', 18), field), groups), body);
  body.onkeydown = e => { // arrows walk over the cards as they stand
    if (!['ArrowDown', 'ArrowUp', 'ArrowLeft', 'ArrowRight'].includes(e.key) || !e.target.closest('.card > button')) return; const all = [...body.querySelectorAll('.card > button')], k = all.indexOf(e.target), a = e.target.getBoundingClientRect(); e.preventDefault(); e.stopPropagation(); let to = null;
    if (e.key === 'ArrowLeft') to = all[k - 1]; else if (e.key === 'ArrowRight') to = all[k + 1]; else { const down = e.key === 'ArrowDown'; let best = 1e9; for (const b of all) { const r = b.getBoundingClientRect(), dy = down ? r.top - a.top : a.top - r.top; if (dy < 10) continue; const d = dy * 4 + Math.abs(r.left - a.left); if (d < best) { best = d; to = b; } } } to?.focus();
  };
  addEventListener('pointermove', e => { if (!dragging) return; const d = dragging; if (!d.ghost && Math.hypot(e.clientX - d.x, e.clientY - d.y) > 6) lift(d); if (d.ghost) carry(d, e); }); addEventListener('pointerup', e => { const d = dragging; dragging = null; if (!d?.ghost) return; d.ghost.remove(); document.body.classList.remove('carrying'); d.done = true; if (over(e)) drop(d.what, e.clientX, e.clientY); else if (!root.contains(document.elementFromPoint(e.clientX, e.clientY))) emit('say', { text: 'Let go over the plan to place it.' }); });
  addEventListener('pointercancel', stop); addEventListener('keydown', e => { if (e.key === 'Escape' && dragging?.ghost) { stop(); e.stopPropagation(); } }, true); function stop() { dragging?.ghost?.remove(); document.body.classList.remove('carrying'); dragging = null; }
  const over = e => document.elementFromPoint(e.clientX, e.clientY)?.closest('#plan-pane') && store.mode !== '3d';
  function lift(d) { const w = d.what, k = scale(); d.ghost = el('div.carried', null, picture(w)); d.w = Math.max(24, w.width * k); d.h = Math.max(24, w.depth * k); document.body.append(d.ghost); document.body.classList.add('carrying'); }
  function carry(d, e) { const o = over(e); d.ghost.classList.toggle('on', !!o); const w = o ? d.w : 72, h = o ? d.h : 72; d.ghost.style.cssText = `width:${w}px;height:${h}px;transform:translate(${e.clientX - w / 2}px,${e.clientY - h / 2}px)`; }
  on('tool', mark); on('view', () => { if (body.dataset.units !== store.units) fill(); }); fill(); return { focus: () => field.focus(), variant };
}
function fill() {
  const hits = search(field.value); body.dataset.units = store.units; cards.clear(); body.replaceChildren();
  if (hits) { const l = only < 0 ? hits : hits.filter(t => typesIn(only).includes(t)); body.append(l.length ? el('div.grid', null, l.map(card)) : el('p.empty', null, `Nothing is called "${field.value}". `, el('button.link', { type: 'button', onclick: () => { field.value = ''; fill(); field.focus(); } }, 'Show everything'))); }
  else for (let i = 0; i < groupCount; i++) if (only < 0 || only === i) { const l = typesIn(i); if (l.length) body.append(el('section', null, el('h3', null, groupName(i)), el('div.grid', null, l.map(card)))); }
  mark();
}
function card(type) {
  const v = variant(type), img = picture(v), size = el('small', null, sizeText(v)), b = el('button', { type: 'button', 'aria-pressed': 'false', title: `${nameOfType(type)}: click, then click the plan. Or drag it over.` }, img, el('b', null, nameOfType(type)), size), c = el('div.card', null, b); let press = null;
  b.onpointerdown = e => { if (e.button) return; press = dragging = { type, what: variant(type), x: e.clientX, y: e.clientY }; if (e.pointerType !== 'mouse') b.releasePointerCapture?.(e.pointerId); }; b.ondragstart = () => false;
  b.onclick = () => { if (press?.done) { press = null; return; } if (store.tool.name === 'furniture' && store.tool.type === type) return setTool('select'); take(type); }; cards.set(type, { c, b }); return c;
}
const sizeText = v => footprint(v.width, v.depth);
function take(type) { setTool('furniture', variant(type)); }
/// The chosen card shows its looks and sizes under it.
function mark() {
  for (const [type, { c, b }] of cards) {
    const on = store.tool.name === 'furniture' && store.tool.type === type; b.setAttribute('aria-pressed', String(on)); c.classList.toggle('on', on); c.querySelector('.variants')?.remove(); if (!on) continue;
    const looks = styles(type), sizes = presets(type).filter(p => p.look < 0 || p.look === (store.tool.style ?? 0)), v = variant(type), pick = patch => { chosen.set(type, { style: 0, preset: 0, ...chosen.get(type), ...patch }); const n = variant(type), i = picture(n); c.querySelector('button .thumb').replaceWith(i); c.querySelector('button small').textContent = sizeText(n); const f = document.activeElement?.dataset?.pick; setTool('furniture', { ...n, rot: store.tool.rot }); if (f) c.querySelector(`[data-pick="${f}"]`)?.focus(); }; if (looks.length < 2 && sizes.length < 2) continue;
    const st = store.tool.style ?? 0, pr = sizes.findIndex(p => p.width === store.tool.width && p.depth === store.tool.depth && p.height === store.tool.height);
    const box = el('div.variants', null, looks.length > 1 && el('div.looks', { role: 'group', 'aria-label': 'Look' }, looks.map(s => { const e = el('button', { type: 'button', 'aria-pressed': String(s.style === st), title: s.name, onclick: () => pick({ style: s.style, preset: s.preset }) }, picture({ type, style: s.style, ...s.size }), el('span', null, s.name)); e.dataset.pick = 's' + s.style; return e; })), sizes.length > 1 && el('div.sizes', { role: 'group', 'aria-label': 'Size' }, sizes.map(p => { const e = el('button.chip', { type: 'button', 'aria-pressed': String(p.preset === pr), title: sizeText(p), onclick: () => pick({ preset: p.preset }) }, p.name); e.dataset.pick = 'p' + p.preset; return e; }))); c.append(box);
  }
}
