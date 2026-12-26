// Small helpers for the page: elements, icons, lengths in words, floating menus and dialogs. Knows nothing about houses.
import { store } from './store.js';

export const $ = id => document.getElementById(id);
/// el('button.primary', { onclick, title }, 'Text', child, ...): an element. Attributes with a dash or aria go in as they are.
export function el(what, props, ...kids) {
  const [tag, ...cls] = what.split('.'), e = document.createElement(tag || 'div'); if (cls.length) e.className = cls.join(' ');
  for (const [k, v] of Object.entries(props ?? {})) { if (v === undefined || v === null) continue; if (k.includes('-') || k === 'role' || k === 'for' || k === 'list') e.setAttribute(k, v); else if (k === 'style') e.style.cssText = v; else e[k] = v; }
  e.append(...kids.flat(9).filter(k => k !== null && k !== undefined && k !== false && k !== '')); return e;
}

// ---------- icons: 24 px, one line width ----------
const ICONS = {
  select: '<path d="M6 3.5v15l4-3.7 2.6 5.7 2.4-1.1-2.6-5.6 5.4-.5z"/>',
  room: '<path d="M4 4.5h16v15H4z"/><path d="M4 8h16M7.5 4.5v15" opacity=".45"/>',
  wall: '<path d="M3.5 17.5 17.5 3.5l3 3-14 14z"/><path d="m8 13 3 3M12.5 8.5l3 3" opacity=".6"/>',
  door: '<path d="M4 20V5"/><path d="M4 5c8.5 0 15 6.5 15 15"/><path d="M2.5 20h3M17 20h4.5"/>',
  window: '<path d="M3 8.5h18v7H3zM3 12h18M12 8.5v7"/>',
  stair: '<path d="M3 20h5v-4.5h4.5V11H17V6.5h4"/><path d="m5 10 6-6m0 0H7m4 0v4" opacity=".6"/>',
  floor: '<path d="m12 5 9 5-9 5-9-5z"/><path d="m3 14 9 5 9-5" opacity=".5"/>',
  hole: '<path d="M3.5 4.5h17v15h-17z"/><path d="M8 8.5h8v7H8z" stroke-dasharray="2.5 2"/>',
  label: '<path d="M4 7V4.5h16V7M12 4.5v15M9 19.5h6"/>',
  measure: '<path d="M2.5 15.5 15.5 2.5l6 6-13 13z"/><path d="m6 12 2 2m1-5 3 3m0-6 2 2m1-5 3 3"/>',
  furniture: '<path d="M5 11V7a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v4"/><path d="M3 11.5a2 2 0 0 1 4 0V14h10v-2.5a2 2 0 0 1 4 0V18H3zM5 18v2m14-2v2"/>',
  undo: '<path d="M8 5 4 9l4 4"/><path d="M4 9h10a5.5 5.5 0 0 1 0 11h-3"/>', redo: '<path d="m16 5 4 4-4 4"/><path d="M20 9H10a5.5 5.5 0 0 0 0 11h3"/>',
  copy: '<path d="M8 8h12v12H8z"/><path d="M16 8V4H4v12h4"/>', trash: '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5m4-5v5"/>',
  turn: '<path d="M19.5 12a7.5 7.5 0 1 1-2.2-5.3"/><path d="M18 2.5v4.700h-4.7"/>', turnback: '<path d="M4.5 12a7.5 7.5 0 1 0 2.2-5.3"/><path d="M6 2.5v4.700h4.7"/>',
  flip: '<path d="M12 3v18" stroke-dasharray="2.5 2"/><path d="M9 7v10H3zM15 7v10h6z"/>', look: '<path d="M4 15.5 14.5 5a2.1 2.1 0 0 1 3 0l1.5 1.5a2.1 2.1 0 0 1 0 3L8.5 20H4z"/><path d="m12.5 7 4.5 4.5"/>',
  size: '<path d="M4 9V4h5M20 15v5h-5M4 4l6.5 6.5M20 20l-6.5-6.5"/>', move: '<path d="M12 3v18M3 12h18M12 3 9.5 5.5M12 3l2.5 2.5M12 21l-2.5-2.5M12 21l2.5-2.5M3 12l2.5-2.5M3 12l2.5 2.5M21 12l-2.5-2.5M21 12l-2.5 2.5"/>',
  same: '<path d="M4 4h9v9H4z"/><path d="M17 14v6m-3-3h6"/>', split: '<path d="M3 10h7v4H3zM14 10h7v4h-7zM12 5v14" />', inner: '<path d="M3 10.5h18v3H3z"/>', outer: '<path d="M3 8.5h18v7H3z" fill="currentColor" fill-opacity=".3"/>',
  back: '<path d="M4 4v16"/><path d="M9 8h10v8H9z"/>', plus: '<path d="M12 5v14M5 12h14"/>', minus: '<path d="M5 12h14"/>', close: '<path d="m6 6 12 12M18 6 6 18"/>', check: '<path d="m5 12.5 4.5 4.5L19 7.5"/>', chev: '<path d="m9 6 6 6-6 6"/>', down: '<path d="m6 9 6 6 6-6"/>',
  sun: '<circle cx="12" cy="12" r="4"/><path d="M12 3v2m0 14v2M3 12h2m14 0h2M5.6 5.6 7 7m10 10 1.4 1.400M5.6 18.4 7 17M17 7l1.4-1.4"/>', moon: '<path d="M19.5 14.5A8 8 0 0 1 9.5 4.5a8 8 0 1 0 10 10z"/>',
  help: '<circle cx="12" cy="12" r="8.5"/><path d="M9.7 9.700a2.4 2.4 0 1 1 3.5 2.200c-.8.4-1.2.9-1.2 1.800M12 16.5v.1"/>', layers: '<path d="m12 4 8.5 4.5L12 13 3.5 8.5zM3.5 12.5 12 17l8.5-4.5M3.5 16.5 12 21l8.5-4.5"/>',
  fit: '<path d="M4 9V4h5M15 4h5v5M20 15v5h-5M9 20H4v-5"/>', search: '<circle cx="10.5" cy="10.5" r="6"/><path d="m15 15 5 5"/>', warn: '<path d="M12 4 21 19.5H3zM12 10v4.5m0 2.300v.1"/>',
  flow: '<path d="M3 8c3-3 6-3 9 0s6 3 9 0M3 13c3-3 6-3 9 0s6 3 9 0M3 18c3-3 6-3 9 0s6 3 9 0"/>', draft: '<path d="M10 14V5a2 2 0 0 1 4 0v9a4 4 0 1 1-4 0z"/><path d="M12 9v8"/>', wiring: '<path d="M13 3 6 13.5h5L10 21l8-11h-5.5z"/>',
  open: '<path d="M3 19V5h6l2 2.5h8V10M3 19l3-9h15.5L19 19z"/>', save: '<path d="M12 4v11m0 0-4-4m4 4 4-4M4 16.5V20h16v-3.5"/>', image: '<path d="M4 5h16v14H4zM4 16l5-5 4 4 3-3 4 4"/><circle cx="15.5" cy="9" r="1.3"/>', print: '<path d="M7 9V4h10v5M7 17H4V9h16v8h-3M7 14h10v6H7z"/>', more: '<path d="M5 12h.1M12 12h.1M19 12h.1" stroke-width="3"/>',
  vr: '<path d="M3 8.5h18v8h-5.5L13.5 14h-3l-2 2.5H3z"/>', bulk: '<path d="M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z"/>',
};
export function icon(name, size = 20) { const s = document.createElement('span'); s.className = 'ico'; s.innerHTML = `<svg viewBox="0 0 24 24" width="${size}" height="${size}" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICONS[name] ?? ''}</svg>`; return s; }

// ---------- lengths ----------
const M_TO_FT = 0.09290304;
/// A length in mm as people read it: 12' 6 1/4" or 3.81 m. small: things under a metre stay in inches or mm.
export function length(mm, small = false) {
  if (store.units === 'm') return small || Math.abs(mm) < 1000 ? `${Math.round(mm)} mm` : `${(mm / 1000).toFixed(3).replace(/\.?0+$/, '')} m`;
  const sign = mm < 0 ? '-' : '', q = Math.round(Math.abs(mm) / 25.4 * 8), inches = q >> 3, e = q & 7, f = e ? (inches || !small ? ' ' : '') + (e % 4 === 0 ? '1/2' : e % 2 === 0 ? e / 2 + '/4' : e + '/8') : '';
  if (small && inches < 48) return `${sign}${inches || !e ? inches : ''}${f}"`;
  const ft = Math.floor(inches / 12), i = inches % 12; if (!ft && (i || e)) return `${sign}${i || !e ? i : ''}${i ? f : f.trim()}"`; return `${sign}${ft}'${i || e ? ` ${i}${f}"` : ''}`;
}
export const area = mm2 => store.units === 'm' ? `${(mm2 / 1e6).toFixed(1)} m²` : `${Math.round(mm2 / 1e6 / M_TO_FT).toLocaleString('en')} ft²`;
/// Width and depth of a piece, the way shops give them: 63 × 81 in, or 160 × 205 cm.
export const footprint = (w, d) => { const k = store.units === 'm' ? 10 : 25.4, n = v => k === 10 ? +(v / k).toFixed(1) : Math.round(v / k); return `${n(w)} × ${n(d)} ${k === 10 ? 'cm' : 'in'}`; };
/// Reads 12' 6", 12ft 6 1/2in, 3.81m, 381 cm, 150 in, 3810. A plain number is mm from 100 up; below that it is
/// feet or metres, whichever is showing (for small things inches or mm). null when it is no length.
export function parseLength(text, small = false) {
  const s = String(text).trim().toLowerCase().replace(/[’′]/g, "'").replace(/[”″]|''/g, '"').replace(/,/g, '.').replace(/½/g, ' 1/2').replace(/¼/g, ' 1/4').replace(/¾/g, ' 3/4'); if (!s) return null;
  const minus = s.startsWith('-') ? -1 : 1, body = s.replace(/^[-+]\s*/, ''), num = t => { let v = 0; for (const p of t.trim().split(/\s+/)) { const f = p.match(/^(\d+)\/(\d+)$/); if (f && +f[2]) v += f[1] / f[2]; else if (/^\d*\.?\d+$|^\d+\.$/.test(p)) v += +p; else return NaN; } return v; };
  let m = body.match(/^([\d.\s/]+)$/), v;
  if (m) { v = num(m[1]); if (v < 100) v *= store.units === 'm' ? (small ? 1 : 1000) : small ? 25.4 : 304.8; }
  else if ((m = body.match(/^([\d.\s/]+)\s*(mm|cm|m|meters?|metres?)$/))) v = num(m[1]) * ({ mm: 1, cm: 10 }[m[2]] ?? 1000);
  else if ((m = body.match(/^(?:([\d.\s/]+)\s*(?:'|ft|feet|foot))?\s*-?\s*(?:([\d.\s/]+)\s*(?:"|in|inch|inches)?)?$/))) v = (m[1] ? num(m[1]) * 304.8 : 0) + (m[2] ? num(m[2]) * 25.4 : 0);
  return Number.isFinite(v) ? Math.round(minus * v) : null;
}

// ---------- floating things ----------
let pop = null;
/// Shows a floating element at a point or beside an anchor, inside the window. onclose is told once. Only one at a time.
export function popup(box, where, { onclose, focus = false, anchor = null } = {}) {
  closePopup(); document.body.append(box); box.classList.add('pop'); place(box, where); pop = { box, onclose, anchor, back: focus ? document.activeElement : null };
  anchor?.setAttribute('aria-expanded', 'true'); if (focus) (box.querySelector('input, button:not(:disabled), [tabindex="0"]') ?? box).focus(); return box;
}
export function place(box, { x, y, rect, side = 'below' }) {
  const w = box.offsetWidth, h = box.offsetHeight, W = innerWidth, H = innerHeight, gap = 8; let l, t;
  if (rect && side === 'right') { l = rect.right + 4; if (l + w > W - gap) l = rect.left - w - 4; t = rect.top - 5; } else if (rect) { l = rect.left; t = rect.bottom + 6; if (t + h > H - gap && rect.top - h - 6 > gap) t = rect.top - h - 6; } else { l = x + 10; t = y + 10; if (l + w > W - gap) l = x - w - 10; if (t + h > H - gap) t = y - h - 10; }
  box.style.left = Math.max(gap, Math.min(W - w - gap, l)) + 'px'; box.style.top = Math.max(gap, Math.min(H - h - gap, t)) + 'px';
}
export function closePopup() { if (!pop) return false; const p = pop; pop = null; const inside = p.box.contains(document.activeElement); p.box.remove(); p.anchor?.setAttribute('aria-expanded', 'false'); if (inside && p.back?.isConnected) p.back.focus(); p.onclose?.(); return true; }
export const popupOpen = () => pop?.box ?? null;
/// A button that opens what make() returns, and closes it again.
export function dropdown(button, make, side) { button.setAttribute('aria-haspopup', 'true'); button.setAttribute('aria-expanded', 'false'); button.addEventListener('click', e => { if (pop?.anchor === button) return void closePopup(); popup(make(), { rect: button.getBoundingClientRect(), side }, { anchor: button, focus: e.detail === 0 }); }); return button; }
addEventListener('pointerdown', e => { if (pop && !pop.box.contains(e.target) && !pop.anchor?.contains(e.target)) closePopup(); }, true);
addEventListener('wheel', e => { if (pop && !pop.box.contains(e.target)) closePopup(); }, { capture: true, passive: true });
addEventListener('resize', closePopup); addEventListener('blur', () => { if (pop?.box.classList.contains('menu')) closePopup(); });

/// A list of choices: { label, icon, key, danger, run, sub: () => items, picture, on, title, note }; '-' is a line; { head } a heading. Arrow keys walk through it.
export function menuBox(items, { label = 'Choices', cls = '' } = {}) {
  const box = el('div.menu' + (cls && '.' + cls), { role: 'menu', 'aria-label': label });
  const rows = items.map(i => {
    if (i === '-') return el('hr', { role: 'separator' }); if (i.head !== undefined) return el('div.menuhead', { role: 'presentation' }, i.head, i.small && el('small', null, i.small)); if (i.node) return i.node;
    const b = el('button' + (i.danger ? '.danger' : '') + (i.picture !== undefined ? '.pictured' : ''), { type: 'button', role: i.on === undefined ? 'menuitem' : 'menuitemradio', tabIndex: -1, disabled: !!i.disabled, title: i.title, 'aria-checked': i.on === undefined ? null : String(!!i.on) }, i.picture !== undefined ? i.picture : i.icon && icon(i.icon, 18), el('span.what', null, i.label, i.note && el('small', null, i.note)), i.key && el('kbd', null, i.key), i.sub && icon('chev', 14), i.on && icon('check', 16));
    b.dataset.act = i.id ?? ''; if (i.sub) b.setAttribute('aria-haspopup', 'true');
    b.onclick = () => { if (i.sub) return unfold(box, b, i); if (i.keep) return void i.run(b); closePopup(); i.run?.(b); };
    if (i.sub) b.onpointerenter = e => { if (e.pointerType === 'mouse') box.timer = setTimeout(() => unfold(box, b, i), 160); }; b.onpointerleave = () => clearTimeout(box.timer);
    return b;
  });
  box.append(...rows); box.onkeydown = e => {
    const all = [...e.currentTarget.querySelectorAll('button:not(:disabled), input')].filter(b => b.offsetParent), k = all.indexOf(document.activeElement);
    if (document.activeElement?.tagName === 'INPUT' && e.key !== 'ArrowDown' && e.key !== 'ArrowUp' && e.key !== 'Escape') return void e.stopPropagation();
    if (e.key === 'ArrowDown') all[(k + 1) % all.length]?.focus(); else if (e.key === 'ArrowUp') all[(k - 1 + all.length) % all.length]?.focus(); else if (e.key === 'Home') all[0]?.focus(); else if (e.key === 'End') all.at(-1)?.focus();
    else if (e.key === 'ArrowRight' && document.activeElement?.getAttribute('aria-haspopup')) { document.activeElement.click(); box.querySelector('.sub button, .sub input')?.focus(); } else if (e.key === 'ArrowLeft' && box.querySelector('.sub')) { const o = box.querySelector('[aria-expanded="true"]'); fold(box); o?.focus(); } else return;
    e.preventDefault(); e.stopPropagation();
  }; return box;
}
function fold(box) { box.querySelector('.sub')?.remove(); box.querySelector('[aria-expanded="true"]')?.setAttribute('aria-expanded', 'false'); }
function unfold(box, b, i) {
  if (b.getAttribute('aria-expanded') === 'true') return; fold(box); b.setAttribute('aria-expanded', 'true'); const sub = menuBox(i.sub(), { label: i.label }); sub.classList.add('sub'); sub.onkeydown = null; if (i.wide) sub.classList.add('wide');
  box.append(sub); const r = b.getBoundingClientRect(), o = box.getBoundingClientRect(); // fixed boxes inside a fixed box: placed in the window, then taken back to the menu's own corner
  if (innerWidth < 620) { sub.classList.add('inline'); b.after(sub); place(box, { x: o.left - 10, y: o.top - 10 }); return; } place(sub, { rect: r, side: 'right' }); sub.style.left = parseFloat(sub.style.left) - o.left - 1 + 'px'; sub.style.top = parseFloat(sub.style.top) - o.top - 1 + 'px';
}

/// A dialog in the middle. Esc and a press outside close it.
export function dialog(title, body, { cls = '', onclose } = {}) {
  closePopup(); const head = el('header', null, el('h2', null, title), el('button.iconbtn', { type: 'button', title: 'Close', 'aria-label': 'Close', onclick: () => d.close() }, icon('close'))), d = el('dialog' + (cls && '.' + cls), { 'aria-label': title }, head, el('div.body', null, body));
  let down = null; d.addEventListener('pointerdown', e => { down = e.target; }); d.addEventListener('click', e => { if (e.target === d && down === d) d.close(); }); d.addEventListener('close', () => { d.remove(); onclose?.(); }); d.addEventListener('keydown', e => e.stopPropagation()); document.body.append(d); d.showModal(); return d;
}

let toastTimer = 0;
/// A short message over the plan, with an optional button.
export function toast(text, { bad = false, action, run, ms = 4200 } = {}) {
  const t = $('toast'); clearTimeout(toastTimer); t.className = 'show' + (bad ? ' bad' : ''); t.replaceChildren(bad ? icon('warn', 18) : '', el('span', null, text), action ? el('button', { type: 'button', onclick: () => { hideToast(); run(); } }, action) : ''); toastTimer = setTimeout(hideToast, action ? Math.max(ms, 9000) : ms);
}
export function hideToast() { $('toast').className = ''; }

/// A text field for a length. commit(mm) is called when it changed; the text goes back when it is no length.
export function lengthField(label, mm, commit, { small = false, mixed = false, title, id } = {}) {
  const shown = mixed ? '' : length(mm, small), input = el('input', { type: 'text', value: shown, placeholder: mixed ? 'Mixed' : '', autocomplete: 'off', spellcheck: false, 'aria-label': label, title: title ?? `Also understands 12' 6", 3.81m, 150 in or 3810 (mm)` }); if (id) input.dataset.field = id;
  let was = shown; const go = () => { if (input.value === was) return; const v = parseLength(input.value, small); if (v === null) { input.classList.add('wrong'); toast(`"${input.value}" is not a length. Try 12' 6", 3.81m or 150 in.`, { bad: true }); input.value = was; setTimeout(() => input.classList.remove('wrong'), 900); return; } input.value = was = length(v, small); commit(v); };
  input.onchange = go; input.onfocus = () => input.select(); input.onkeydown = e => { if (e.key === 'Enter') { go(); input.select(); } if (e.key === 'Escape') { input.value = was; input.blur(); } if ((e.key === 'ArrowUp' || e.key === 'ArrowDown') && !mixed) { e.preventDefault(); const st = (store.units === 'm' ? 10 : 25.4) * (e.shiftKey ? (store.units === 'm' ? 10 : 12) : 1), v = parseLength(input.value, small); if (v !== null) { input.value = length(v + (e.key === 'ArrowUp' ? st : -st), small); } } e.stopPropagation(); };
  return el('label.field', null, el('span', null, label), input);
}
