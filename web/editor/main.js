// The page around the plan: bars, tools, menus, keys, checks. What the house is lives in store.js, what may be done to it in Core.
import * as K from '../kernel.js';
import * as THREE from 'three';
import * as St from './store.js';
import { createPlan } from './plan.js';
import { createView3d } from './view3d.js';
import flow from './analysis/flow.js';
import draft from './analysis/draft.js';
import wiring from './analysis/wiring.js';
import * as flowParts from './analysis/flow.js';
import * as draftParts from './analysis/draft.js';
import * as wiringParts from './analysis/wiring.js';
import { $, el, icon, dropdown, menuBox, popup, popupOpen, closePopup, dialog, toast, length, area, footprint } from './ui.js';
import { createLibrary } from './library.js';
import { createInspector, draw as drawInspector } from './inspector.js';
import { actionsFor, act, copy, paste, clipboard } from './actions.js';
import { copyForVRChat, pasteFromVRChat, readCode, looksLikeCode, checkedCode } from './codebox.js';
import * as F from './files.js';
import * as H from './house.js';
import { nameOf, nameOfType, OPENINGS, USES, openingStyles, styles, presets, levelName } from './catalog.js';
import { picture } from './thumbs.js';
import * as starters from './starters.js';
const { store, on, emit, say, rec, setTool, setView, select, goLevel, levels, list } = St, { HBSchema: S } = K;

// ---------- what this browser remembers of the page ----------
const PAGE = 'house-builder.page', page = (() => { try { return JSON.parse(localStorage.getItem(PAGE)) ?? {}; } catch { return {}; } })();
const keep = patch => { Object.assign(page, patch); try { localStorage.setItem(PAGE, JSON.stringify(page)); } catch { /* it works without */ } };
if (page.units) store.units = page.units; else if (!/^en-(US|LR)|^my/i.test(navigator.language)) store.units = 'm'; if (page.layers) Object.assign(store.layers, page.layers);
const small = matchMedia('(max-width: 760px)'), narrow = matchMedia('(max-width: 1180px)');

// ---------- the plan and the 3D view ----------
const CHECKS = [{ ...flow, id: 'flow', title: 'Feng shui', icon: 'flow', it: flow }, { ...draft, id: 'draft', title: 'Air & heat', icon: 'draft', it: draft }, { ...wiring, id: 'wiring', title: 'Wiring', icon: 'wiring', it: wiring }];
const check = { result: null, version: -1, run: 0, busy: false, error: '' }, checkOn = () => CHECKS.find(c => c.id === store.analysis);
/// What the plan paints over itself. A fault in a check switches off its picture, never the plan.
function overlay() { const c = checkOn(); if (!c || !check.result) return null; return { result: check.result, over: !!c.it.over, animate: !!(c.it.animate ?? animates[c.id]), draw(ctx, view, r) { ctx.save(); try { c.it.draw(ctx, view, r); } catch (e) { broken(e); } finally { ctx.restore(); } } }; }
const named = (m, k) => m[k], animates = { flow: named(flowParts, 'animate'), draft: named(draftParts, 'animate'), wiring: named(wiringParts, 'animate') };
const canvas = $('plan'); let plan, view3d = null;

// ---------- top bar ----------
const iconButton = (name, title, run, id) => el('button.iconbtn', { type: 'button', title, 'aria-label': title.replace(/ \(.*/, ''), onclick: run, id }, icon(name));
function topBar() {
  dropdown($('menu-house'), () => menuBox([{ id: 'new', label: 'New or example', icon: 'plus', run: startNew }, { id: 'open', label: 'Open file', icon: 'open', key: 'Ctrl O', run: F.pickFile }, { id: 'save', label: 'Save file', icon: 'save', key: 'Ctrl S', run: F.saveJson }, { id: 'recent', label: 'Recent', icon: 'undo', sub: recentItems, disabled: !F.recent().length }, '-', { id: 'pastecode', label: 'Paste from VRChat', icon: 'vr', run: () => pasteFromVRChat() }, { id: 'copycode', label: 'Copy for VRChat', icon: 'copy', key: 'C', run: copyForVRChat }, '-', { id: 'png', label: 'Save picture (PNG)', icon: 'image', run: () => F.savePng(plan, canvas) }, { id: 'svg', label: 'Save drawing (SVG)', icon: 'image', run: () => F.saveSvg(plan) }, { id: 'print', label: 'Print', icon: 'print', key: 'Ctrl P', run: () => F.print(plan, canvas) }, ...(small.matches ? ['-', { id: 'dark', label: dark() ? 'Light colours' : 'Dark colours', icon: 'moon', run: () => theme(dark() ? 'light' : 'dark') }, { id: 'feet', label: store.units === 'm' ? 'Show feet' : 'Show metres', icon: 'measure', run: swapUnits }] : [])], { label: 'House' }));
  const name = $('name'); name.onchange = () => { store.name = name.value.trim() || 'My house'; name.value = store.name; emit('name'); }; name.onkeydown = e => { e.stopPropagation(); if (e.key === 'Enter' || e.key === 'Escape') { if (e.key === 'Escape') name.value = store.name; name.blur(); } };
  $('history').append(iconButton('undo', 'Undo (Ctrl+Z)', St.undo, 'undo'), iconButton('redo', 'Redo (Ctrl+Shift+Z)', St.redo, 'redo'));
  $('modes').append(...[['2d', '2D', '1'], ['split', 'Split', '2'], ['3d', '3D', '3']].map(([m, t, k]) => { const b = el('button', { type: 'button', title: `${t} (${k})`, onclick: () => mode(m) }, t); b.dataset.mode = m; return b; }));
  const units = el('button.iconbtn.text', { type: 'button', title: 'Feet or metres', id: 'units', onclick: swapUnits }), layers = dropdown(iconButton('layers', 'What the plan shows', null, 'layers'), layerMenu);
  $('options').append(units, layers, iconButton('moon', 'Light or dark', () => theme(dark() ? 'light' : 'dark'), 'theme'), iconButton('help', 'Keys and help (?)', shortcuts, 'help')); $('copy').append(icon('vr'), el('span', null, 'Copy for VRChat')); $('copy').title = 'Copies this house as a code to paste in the world (C)'; $('copy').onclick = copyForVRChat;
}
const swapUnits = () => { setView({ units: store.units === 'm' ? 'ft' : 'm' }); keep({ units: store.units }); };
const recentItems = () => F.recent().slice(0, 8).map(h => ({ label: h.name || 'My house', note: new Date(h.at).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' }), run: () => { if (F.reopen(h)) plan.fit(); } }));
const LAYERS = [['furniture', 'Furniture'], ['dims', 'Measurements'], ['labels', 'Room names'], ['grid', 'Grid'], ['below', 'Floor below'], ['wiring', 'Wiring'], ['pipes', 'Pipes']];
function layerMenu() {
  const serve = wiringParts['applyServices'], items = [{ head: 'Show on the plan' }, ...LAYERS.map(([k, label]) => ({ id: 'layer-' + k, label, on: store.layers[k], keep: true, run: b => { setView({ layers: { ...store.layers, [k]: !store.layers[k] } }); keep({ layers: store.layers }); b.setAttribute('aria-checked', String(store.layers[k])); } }))];
  if (serve) items.push('-', { head: 'Draw for me' }, ...[['Wiring', K.HBServices.ELECTRIC, 'wiring'], ['Pipes', K.HBServices.PLUMBING, 'pipes']].map(([label, what, layer]) => ({ id: 'serve-' + layer, label, icon: layer === 'wiring' ? 'wiring' : 'flow', run: async () => { try { await serve(what); setView({ layers: { ...store.layers, [layer]: true } }); } catch (e) { toast(`This did not work: ${e.message}`, { bad: true }); } } })));
  const box = menuBox(items, { label: 'Layers' }); box.classList.add('ticks'); return box;
}
const dark = () => { const t = document.documentElement.dataset.theme; return t ? t === 'dark' : matchMedia('(prefers-color-scheme: dark)').matches; };
function theme(t) { if (t) { document.documentElement.dataset.theme = t; keep({ theme: t }); } $('theme').replaceChildren(icon(dark() ? 'sun' : 'moon')); emit('theme', dark()); emit('view'); }
matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => theme());
/// 2D, 3D or both. On a phone both do not fit side by side, so they stack.
function mode(m) { if (m === store.mode) return; setView({ mode: m }); keep({ mode: m }); emit('fit'); }
let shown = '';
function showMode() {
  if (shown === store.mode) return; shown = store.mode; $('panes').dataset.mode = store.mode; for (const b of $('modes').children) b.setAttribute('aria-pressed', String(b.dataset.mode === store.mode)); const three = store.mode !== '2d';
  if (three && !view3d) { try { view3d = createView3d($('view3d'), { controls: false }); paint3d(); } catch (e) { console.warn('3D', e); $('view3d').replaceChildren(el('p.empty', null, '3D does not work in this browser. The plan does.')); } }
  view3d?.show(three); if (!three) walk(false); emit('resize'); dispatchEvent(new Event('resize'));
}
let walking = false; function walk(w) { if (walking === w) return; walking = w; view3d?.mode(w ? 'walk' : 'orbit'); eyes(); if (w) say('Walk with W A S D or the arrow keys, look with the mouse. Esc stops.'); }
function eyes() { $('eyes').replaceChildren(...[['near', 'Open'], ['cut', 'Cut'], ['full', 'Walls']].map(([m, t]) => el('button', { type: 'button', 'aria-pressed': String((store.walls3d ?? 'near') === m), onclick: () => { view3d?.walls(m); eyes(); } }, t)), ...[[false, 'Look around'], [true, 'Walk']].map(([w, t]) => el('button', { type: 'button', 'aria-pressed': String(walking === w), onclick: () => walk(w) }, t)), el('button', { type: 'button', title: 'Fit the house in the picture', 'aria-label': 'Fit', onclick: () => view3d?.fit() }, icon('fit', 16))); }

// ---------- tools ----------
const TOOLS = [['select', 'Select', 'V', 'Click a thing for choices, drag to move it. Drag over bare ground to select many.'], '-', ['room', 'Room', 'R', 'Drag from corner to corner. A straight line makes a wall.'], ['wall', 'Wall', 'W', 'Drag from point to point. Walls join by themselves.'], ['door', 'Door', 'D', 'Click a wall, or drag along it for the width.'], ['window', 'Window', 'N', 'Click a wall, or drag along it for the width.'], ['stair', 'Stairs', 'S', 'Click where the first step goes, or drag the way up.'], ['floor', 'Floor', 'G', 'Drag a floor without walls, for a terrace.'], ['hole', 'Hole', 'H', 'Drag an opening in the floor.'], '-', ['furniture', 'Furniture', 'F', 'Choose a piece, then click the plan.'], ['label', 'Name', 'L', 'Click in a room to say what it is for.'], ['measure', 'Measure', 'M', 'Drag between two points.']];
const last = { door: { type: -1, style: 0 }, window: { type: S.OP_WINDOW, style: 0 }, wall: { role: -1 }, label: { use: 1 } }; let library;
/// Takes a tool. The furniture tool opens the library when nothing is chosen yet.
function pick(name) { if (name === 'furniture') { const open = document.body.classList.contains('library-open'); if (store.tool.name === 'furniture') return setTool('select'); if (open && !small.matches) { showLibrary(false); return; } showLibrary(true); if (!small.matches) library.focus(); return; } setTool(name, last[name] ?? {}); canvas.focus({ preventScroll: true }); }
function rail() { $('rail').append(...TOOLS.map(t => { if (t === '-') return el('hr'); const b = el('button', { type: 'button', title: `${t[1]} (${t[2]}). ${t[3]}`, 'aria-keyshortcuts': t[2], onclick: () => pick(t[0]) }, icon(t[0], 22), el('span', null, t[1])); b.dataset.tool = t[0]; return b; })); }
function showLibrary(open) { document.body.classList.toggle('library-open', open); if (!narrow.matches) keep({ library: open }); markTool(); }
function markTool() { const t = store.tool.name; for (const b of $('rail').querySelectorAll('button')) { const k = b.dataset.tool; b.setAttribute('aria-pressed', String(k === t)); if (k === 'furniture') b.setAttribute('aria-expanded', String(document.body.classList.contains('library-open'))); } document.body.dataset.tool = t; toolOptions(); hint(); }
/// The strip over the plan: what the tool in hand will make.
function toolOptions() {
  const t = store.tool, bar = $('toolbar'), info = TOOLS.find(x => x[0] === t.name), set = patch => { const n = { ...t, ...patch }; delete n.name; if (last[t.name]) last[t.name] = n; setTool(t.name, n); };
  const f = document.activeElement?.dataset?.opt, seg = (label, options, value, key) => el('div.seg', { role: 'group', 'aria-label': label }, options.map(([v, n]) => { const b = el('button', { type: 'button', 'aria-pressed': String(v === value), onclick: () => set({ [key]: v, ...(key === 'type' ? { style: 0, width: undefined, height: undefined, sill: undefined } : {}) }) }, n); b.dataset.opt = key + v; return b; }));
  const look = (all, value, pic) => all.length > 1 && dropdown(el('button.quiet', { type: 'button' }, 'Look: ' + (all[value]?.name ?? ''), icon('down', 14)), () => menuBox(all.map(s => ({ label: s.name, on: s.style === value, picture: pic(s.style), run: () => set({ style: s.style }) })), { label: 'Look', cls: 'wide' })); let kids = [];
  if (t.name === 'wall') kids = [seg('Kind of wall', [[-1, 'By itself'], [1, 'Outer'], [0, 'Inner']], t.role ?? -1, 'role')]; else if (t.name === 'door') { const type = t.type ?? -1; kids = [seg('Kind of door', [[-1, 'What fits'], [0, 'Room'], [1, 'Front'], [2, 'Back'], [4, 'Open']], type, 'type'), type >= 0 && look(openingStyles(type), t.style ?? 0, style => picture({ opening: type, style }))]; }
  else if (t.name === 'window') kids = [look(openingStyles(3), t.style ?? 0, style => picture({ opening: 3, style }))]; else if (t.name === 'label') { const s = el('select', { 'aria-label': 'Room is', onchange: () => set({ use: +s.value }) }, USES.map((n, i) => i > 0 && el('option', { value: i, selected: i === t.use }, n))); s.dataset.opt = 'use'; s.onkeydown = e => e.stopPropagation(); kids = [s]; }
  else if (t.name === 'furniture') kids = [picture({ type: t.type, style: t.style, width: t.width, depth: t.depth, height: t.height }), el('span', null, [styles(t.type)[t.style]?.name !== 'Standard' && styles(t.type)[t.style]?.name, nameOfType(t.type)].filter(Boolean).join(' ')), el('small', null, footprint(t.width, t.depth)), look(styles(t.type), t.style ?? 0, style => picture({ type: t.type, style, width: t.width, depth: t.depth, height: t.height })), presets(t.type).length > 1 && dropdown(el('button.quiet', { type: 'button' }, 'Size', icon('down', 14)), () => menuBox(presets(t.type).map(p => ({ label: p.name, note: footprint(p.width, p.depth), on: p.width === t.width && p.depth === t.depth && p.height === t.height, run: () => set({ width: p.width, depth: p.depth, height: p.height }) })), { label: 'Size' })), iconButton('turnback', 'Turn left (Q)', () => turnTool(90)), iconButton('turn', 'Turn right (R)', () => turnTool(-90)), t.rot !== undefined && el('button.quiet', { type: 'button', onclick: () => set({ rot: undefined }) }, 'Face by itself')];
  bar.hidden = t.name === 'select'; bar.replaceChildren(...(bar.hidden ? [] : [t.name !== 'furniture' && el('b', null, info[1]), ...kids, el('button.iconbtn', { type: 'button', title: 'Put the tool away (Esc)', 'aria-label': 'Put the tool away', onclick: () => setTool('select') }, icon('close', 18))]).filter(Boolean)); if (f) bar.querySelector(`[data-opt="${f}"]`)?.focus();
}
function turnTool(by) { const t = store.tool, { name, ...rest } = t; setTool('furniture', { ...rest, rot: (((t.rot ?? 270) + by) % 360 + 360) % 360 }); }

// ---------- storeys: a little section of the house ----------
function storeys() {
  const all = levels().reverse(), box = $('storeys'), key = all.map(l => l.id + ':' + l.height).join() + store.level; if (box.dataset.key === key) return; box.dataset.key = key; const had = box.contains(document.activeElement) && document.activeElement.dataset.level;
  const more = dropdown(el('button.storeymore', { type: 'button', title: 'Add, copy or remove a floor', 'aria-label': 'Add, copy or remove a floor' }, icon('plus', 16)), () => menuBox([{ id: 'copyup', label: 'Copy this floor up', icon: 'copy', sub: () => [['Outer walls and windows', 0], ['All walls, doors and baths', 1], ['Everything', 2]].map(([label, k]) => ({ id: 'copyup-' + k, label, run: () => H.copyUp(k) })) }, { id: 'addlevel', label: 'Add an empty floor on top', icon: 'plus', run: () => H.addLevel(1) }, { id: 'addbasement', label: 'Add a basement', icon: 'plus', run: () => H.addLevel(-1) }, '-', { id: 'dellevel', label: `Delete ${levelName(store.level).toLowerCase()}`, note: 'With all that is on it', icon: 'trash', danger: true, disabled: all.length < 2, run: () => { const n = levelName(store.level); if (H.remove([store.level])) toast(`${n} deleted.`, { action: 'Undo', run: St.undo }); } }], { label: 'Floors' }));
  box.replaceChildren(more, ...all.map(l => { const b = el('button.storey', { type: 'button', 'aria-pressed': String(l.id === store.level), title: `${levelName(l.id)}, ${length(l.height)} high`, onclick: () => goLevel(l.id) }, levelName(l.id)); b.dataset.level = l.id; if (l.elevation < -500) b.classList.add('under'); return b; })); if (had) box.querySelector(`[data-level="${had}"]`)?.focus();
}

// ---------- status ----------
let message = 0; const status = { text: el('span.hint', { role: 'status' }), grid: null, scale: el('span.scale', { title: 'Scale on this screen' }), parts: el('span.parts', { title: 'Parts of the house. Each wall, door and piece is one.' }), code: el('span.codelen', { title: 'Length of the code for VRChat' }) };
const GRIDS = { ft: [[25, '1"'], [51, '2"'], [76, '3"'], [152, '6"'], [305, `1'`]], m: [[10, '1 cm'], [50, '5 cm'], [100, '10 cm'], [250, '25 cm'], [500, '50 cm']] };
function statusBar() {
  status.grid = el('select', { 'aria-label': 'Snap to the grid', title: 'Points snap to this grid', onchange: e => St.setHouse({ size: +e.target.value }, 'Grid changed') }); status.grid.onkeydown = e => e.stopPropagation();
  $('status').append(status.text, el('span.grow'), status.parts, status.code, el('label.snap', null, 'Snap', status.grid), el('span.zoom', null, iconButton('minus', 'Zoom out (-)', () => plan.zoom(1 / 1.25)), status.scale, iconButton('plus', 'Zoom in (+)', () => plan.zoom(1.25)), iconButton('fit', 'Fit the house (0)', () => plan.fit(), 'fit')));
}
function grids() { const g = store.table[S.GRID_SIZE], l = [...GRIDS[store.units]]; if (!l.some(x => x[0] === g)) l.push([g, length(g, true)]); status.grid.replaceChildren(...l.sort((a, b) => a[0] - b[0]).map(([v, t]) => el('option', { value: v, selected: v === g }, t))); }
function hint(text, bad) { clearTimeout(message); status.text.classList.toggle('bad', !!bad); if (text) { status.text.textContent = text; message = setTimeout(hint, 6000); return; } const t = store.tool, one = store.sel.size === 1 ? rec([...store.sel][0]) : null; status.text.textContent = t.name === 'furniture' ? 'Click the plan to place it. R turns it, Esc puts it away.' : t.name !== 'select' ? TOOLS.find(x => x[0] === t.name)[3] : store.sel.size > 1 ? `${store.sel.size} selected. Drag moves them together, Del deletes.` : one ? `${nameOf(one)}. ${one.kind === S.K_FURNITURE ? 'R turns, ' : ''}Del deletes, Enter shows the choices.` : TOOLS[0][3]; }
let counting = 0; function count() { clearTimeout(counting); counting = setTimeout(() => { const n = store.table[S.COUNT], max = K.HBStore.Capacity(store.table); status.parts.textContent = H.many(n, 'part'); status.parts.classList.toggle('bad', n > max * 0.9); let c = 0; try { c = St.toCode().length; } catch (e) { console.warn('code', e); } status.code.textContent = `Code ${c.toLocaleString('en')} characters`; }, 200); }
let ratio = 0; setInterval(() => { const k = scale(); if (Math.abs(k - ratio) < 1e-6) return; ratio = k; const n = 1 / (k * 25.4 / 96); status.scale.textContent = `1:${n >= 100 ? Math.round(n / 5) * 5 : Math.round(n)}`; }, 200);
/// The plan answers points as [x, y] or { x, y }; both are fine here.
const xy = p => Array.isArray(p) || ArrayBuffer.isView(p) ? [p[0], p[1]] : [p.x, p.y], scale = () => { if (!plan) return 0.05; const a = xy(plan.toScreen(0, 0)), b = xy(plan.toScreen(1000, 0)); return Math.hypot(b[0] - a[0], b[1] - a[1]) / 1000; };
const worldAt = (cx, cy) => { const r = canvas.getBoundingClientRect(); return xy(plan.toWorld(cx - r.left, cy - r.top)); }, middle = () => { const r = canvas.getBoundingClientRect(); return worldAt(r.left + r.width / 2, r.top + r.height / 2); };

// ---------- the menu at a thing ----------
const pointer = { x: 0, y: 0, at: 0, down: 0 }; for (const e of ['pointerdown', 'pointermove', 'pointerup']) addEventListener(e, v => { pointer.x = v.clientX; pointer.y = v.clientY; pointer.at = performance.now(); if (e === 'pointerdown') pointer.down = pointer.at; }, true);
let menuAt = 0;
function openMenu(ids, at, where, keys = false) {
  const items = actionsFor(ids, at); if (!items.length || (!ids.length && items.length < 2 && !clipboard.what)) return; menuAt = performance.now(); const l = ids.map(i => rec(i)), r = l[0], room = !r || r.kind === S.K_FLOOR ? at && H.roomAt(...at) : null;
  const title = l.length > 1 ? `${l.length} selected` : room ? room.name : r ? nameOf(r) : 'Here', small = l.length > 1 ? '' : room ? area(room.area) : r?.kind === S.K_WALL ? length(St.along(r).len) : r?.depth ? footprint(r.width, r.depth) : r?.width ? length(r.width, true) : '';
  popup(menuBox([{ head: title, small }, ...items], { label: title, cls: 'context' }), where, { focus: keys });
}
on('menu', m => { const ids = m.ids ?? (store.sel.has(m.id) && store.sel.size ? [...store.sel] : [m.id].filter(Boolean)), r = canvas.getBoundingClientRect(), fresh = performance.now() - pointer.at < 700; openMenu(ids, m.at && xy(m.at), fresh ? { x: pointer.x, y: pointer.y } : { x: r.left + m.x, y: r.top + m.y }); });
canvas.addEventListener('contextmenu', e => { e.preventDefault(); const keys = e.button !== 2, x = e.clientX, y = e.clientY; if (keys) return menuByKey(); setTimeout(() => { if (menuAt > pointer.down || performance.now() - pointer.down > 900) return; const at = worldAt(x, y); if (!store.sel.size && store.hover) select(store.hover); openMenu([...store.sel], at, { x, y }); }, 0); });
function menuByKey() { const ids = [...store.sel], r = rec(ids[0]); let at = null, p; if (r) { at = r.kind === S.K_OPENING ? (() => { const w = rec(r.wall), a = St.along(w), s = r.offset + r.width / 2; return [w.x0 + a.ux * s, w.y0 + a.uy * s]; })() : r.x0 !== undefined ? [(r.x0 + r.x1) / 2, (r.y0 + r.y1) / 2] : [r.x, r.y]; } else at = middle(); p = xy(plan.toScreen(...at)); const b = canvas.getBoundingClientRect(); openMenu(ids, at, { x: b.left + p[0], y: b.top + p[1] }, true); }

// ---------- checks ----------
function checkButtons() { $('checks').append(...CHECKS.map(c => { const b = el('button.check-on', { type: 'button', title: c.about, onclick: () => toggle(c.id) }, icon(c.icon, 18), el('span', null, c.title), el('i.busy')); b.dataset.check = c.id; return b; })); }
let tab = 'inspector', wait = 0;
function toggle(id) { const off = store.analysis === id; check.result = null; check.error = ''; check.version = -1; check.run++; check.busy = false; store.analysis = off ? null : id; tab = off ? 'inspector' : 'findings'; paint3d(); emit('view'); tabs(); if (!off) { if (narrow.matches && !small.matches) document.body.classList.remove('library-open'); if (small.matches) sheet(true); runCheck(); } }
function tabs() {
  const c = checkOn(); for (const b of $('checks').children) { const mine = b.dataset.check === c?.id; b.setAttribute('aria-pressed', String(mine)); b.classList.toggle('working', mine && check.busy); } $('tabs').hidden = !c;
  $('tabs').replaceChildren(...(c ? [['findings', c.title], ['inspector', 'Properties']].map(([k, t]) => { const b = el('button', { type: 'button', role: 'tab', 'aria-selected': String(k === tab), 'aria-controls': k, onclick: () => { tab = k; tabs(); } }, t); return b; }) : [])); $('findings').hidden = !c || tab !== 'findings'; $('inspector').hidden = !!c && tab === 'findings';
}
/// Works a check out again a moment after the last change. A newer run, or another change, ends the older one through tick().
async function runCheck() {
  const c = checkOn(); if (!c) return; const run = ++check.run, version = store.version, live = () => run === check.run && version === store.version; check.busy = true; check.error = ''; tabs(); if (!check.result) panel();
  let last = performance.now(); const tick = async () => { if (performance.now() - last > 8) { await new Promise(r => setTimeout(r)); last = performance.now(); } return live(); }; await new Promise(r => setTimeout(r, 0));
  try { const r = await c.it.run(tick); if (!live()) return; check.result = r ?? null; check.version = version; } catch (e) { if (run !== check.run) return; check.result = null; broken(e); } if (run !== check.run) return; check.busy = false; tabs(); panel(); paint3d(); emit('view');
}
function broken(e) { if (check.error) return; console.warn('check', e); check.error = String(e?.message ?? e); check.result = null; queueMicrotask(() => { panel(); tabs(); emit('view'); }); }
function panel() {
  const c = checkOn(), box = $('findings'); if (!c) return void box.replaceChildren(); const top = box.scrollTop, body = el('div.panelbody'), head = el('div.panelhead', null, el('div', null, el('h2', null, c.title), c.about && el('p', null, c.about)), el('button.iconbtn', { type: 'button', title: 'Close this check', 'aria-label': 'Close this check', onclick: () => toggle(c.id) }, icon('close', 18)));
  if (check.error) body.append(el('p.fact.bad', null, icon('warn', 18), 'This check could not finish. The house is fine.'), el('small', null, check.error), el('button.quiet', { type: 'button', onclick: runCheck }, 'Try again')); else if (check.result) { try { c.it.panel(body, check.result); } catch (e) { broken(e); } } else body.append(el('p.fact.waiting', null, el('i.busy'), check.busy ? 'Working it out...' : 'Nothing to show yet.')); box.replaceChildren(head, body); box.scrollTop = top;
}
function paint3d() { const g = view3d?.group; if (!g) return; for (const c of [...g.children]) { g.remove(c); c.traverse?.(o => o.geometry?.dispose?.()); } const c = checkOn(); if (c?.it.draw3d && check.result) try { c.it.draw3d(THREE, g, check.result); } catch (e) { console.warn('check in 3D', e); } }

// ---------- side sheet on a phone ----------
function sheet(open) { document.body.classList.toggle('side-open', open); }

// ---------- help ----------
function shortcuts() {
  const k = (keys, what) => el('li', null, el('span', null, what), el('span.keys', null, keys.split(' ').map(x => el('kbd', null, x)))), part = (t, ...l) => el('section', null, el('h3', null, t), el('ul.plain', null, l));
  dialog('Keys', el('div.keysheet', null, part('Tools', ...TOOLS.filter(t => t !== '-').map(t => k(t[2], t[1]))), part('What is selected', k('Enter', 'What to do with it'), k('Del', 'Delete'), k('Ctrl D', 'Duplicate'), k('R', 'Turn right, or swing a door'), k('Q', 'Turn left, or flip a door'), k('← ↑ ↓ →', 'Move a step'), k('Shift ←', 'Move ten steps'), k('Ctrl C', 'Copy furniture'), k('Ctrl V', 'Paste it'), k('Ctrl A', 'Select everything here'), k('[ ]', 'Next or last thing'), k('Esc', 'Let go')), part('View', k('1 2 3', 'Plan, both, 3D'), k('0', 'Fit the house'), k('+ -', 'Zoom'), k('PgUp PgDn', 'Floor up or down')), part('House', k('Ctrl Z', 'Undo'), k('Ctrl Shift Z', 'Redo'), k('Ctrl S', 'Save file'), k('Ctrl O', 'Open file'), k('Ctrl P', 'Print'), k('C', 'Copy for VRChat'), k('Ctrl V', 'Open a house code from anywhere'), k('?', 'This list')),
    el('p.fact', null, `Length fields understand 12' 6", 3.81m, 150 in and 3810 (mm).`)), { cls: 'wide' });
}

// ---------- keys ----------
const typing = e => e.target.closest?.('input, textarea, select, [contenteditable]');
/// Walks through the things of this floor, for those without a mouse.
function walkThings(by) { const l = [S.K_WALL, S.K_OPENING, S.K_FURNITURE, S.K_STAIR].flatMap(k => list(k)).map(r => r.id); if (!l.length) return say('Nothing on this floor yet.'); const k = l.indexOf([...store.sel][0]); select(l[(k + by + l.length) % l.length]); }
/// Arrow keys: the plan moves the selection by its own rules.
function nudge(dx, dy) { if (!store.sel.size) return false; if (plan.nudge) plan.nudge(dx, dy); return true; }
function onKey(e) {
  if (e.defaultPrevented || document.querySelector('dialog[open]')) return; const ctrl = e.ctrlKey || e.metaKey, key = e.key.length === 1 ? e.key.toLowerCase() : e.key, menu = popupOpen(), sel = [...store.sel], done = () => { e.preventDefault(); };
  if (menu && key === 'Escape') { done(); return void closePopup(); } if (menu && !menu.contains(document.activeElement) && (key === 'ArrowDown' || key === 'ArrowUp')) { done(); return void menu.querySelector('button:not(:disabled)')?.focus(); } if (typing(e)) return; if (plan.key?.(e)) return void e.preventDefault(); if (menu && (key.length === 1 || key === 'Delete')) closePopup();
  if (ctrl) { const redo = key === 'y' || (key === 'z' && e.shiftKey), f = redo ? St.redo : { z: St.undo, s: F.saveJson, o: F.pickFile, p: () => F.print(plan, canvas), d: () => H.duplicate(sel), a: () => { setTool('select'); select([S.K_WALL, S.K_OPENING, S.K_FURNITURE, S.K_STAIR].flatMap(k => list(k)).map(r => r.id)); } }[key]; if (f) { done(); f(); } return; }
  if (walking) { if (key === 'Escape') { done(); walk(false); } return; } if (e.altKey) return;
  const step = Math.max(10, store.table[S.GRID_SIZE]) * (e.shiftKey ? 10 : 1), arrow = { ArrowLeft: [-step, 0], ArrowRight: [step, 0], ArrowUp: [0, step], ArrowDown: [0, -step] }[key]; const button = e.target.closest?.('button, [role=tab], summary');
  if (arrow) { if (!button && nudge(...arrow)) done(); return; } if (key === 'Enter' || key === ' ') { if (button) return; done(); if (store.tool.name === 'furniture') { const [x, y] = middle(), id = H.placePiece(store.tool, x, y); if (id) { setTool('select'); select(id); } return; } return void (key === 'Enter' && menuByKey()); }
  if (key === 'Escape') { done(); plan.cancel?.(); if (store.tool.name !== 'select') setTool('select'); else if (store.sel.size) select([]); else { sheet(false); if (narrow.matches) showLibrary(false); } return; }
  if ((key === 'Delete' || key === 'Backspace') && sel.length) { done(); return void H.remove(sel); }
  if (store.tool.name === 'furniture' && (key === 'r' || key === 'q')) { done(); return turnTool(key === 'r' ? -90 : 90); }
  if (sel.length && key === 'r') { done(); return H.turn(sel, -90); } if (sel.length && key === 'q') { done(); const r = rec(sel[0]); return r.kind === S.K_OPENING && r.type < S.OP_WINDOW ? act('flip') : H.turn(sel, 90); }
  const tool = TOOLS.find(t => t[2]?.toLowerCase() === key), all = levels(), k = all.findIndex(l => l.id === store.level), f = tool ? () => pick(tool[0]) : { 1: () => mode('2d'), 2: () => mode('split'), 3: () => mode('3d'), 0: () => { plan.fit(); view3d?.fit(); }, '+': () => plan.zoom(1.25), '=': () => plan.zoom(1.25), '-': () => plan.zoom(1 / 1.25), '?': shortcuts, c: copyForVRChat, '[': () => walkThings(-1), ']': () => walkThings(1), PageUp: () => all[k + 1] && goLevel(all[k + 1].id), PageDown: () => all[k - 1] && goLevel(all[k - 1].id) }[key]; if (f) { done(); f(); }
}
addEventListener('keydown', onKey);

// ---------- copy, paste, files dropped on the page ----------
const MARK = 'house-builder pieces ';
addEventListener('copy', e => { if (typing(e) || document.querySelector('dialog[open]') || String(getSelection())) return; const w = copy([...store.sel]); if (w) { e.clipboardData.setData('text/plain', MARK + JSON.stringify(w)); e.preventDefault(); } });
addEventListener('cut', e => { if (typing(e) || document.querySelector('dialog[open]')) return; const ids = [...store.sel], w = copy(ids); if (w) { e.clipboardData.setData('text/plain', MARK + JSON.stringify(w)); e.preventDefault(); H.remove(ids); } });
addEventListener('paste', e => {
  if (typing(e) || document.querySelector('dialog[open]')) return; const s = e.clipboardData?.getData('text/plain') ?? ''; e.preventDefault(); if (s.startsWith(MARK)) { try { const w = JSON.parse(s.slice(MARK.length)), whole = [w.x, w.y].every(Number.isFinite) && w.pieces.every(p => Object.values(p).every(Number.isFinite)); if (whole && JSON.stringify(w) !== JSON.stringify(clipboard.what)) { clipboard.what = w; clipboard.at = null; } } catch { /* not ours after all */ } return void paste(); }
  if (looksLikeCode(s)) return void pasteFromVRChat(s); if (s.trim().startsWith('{') && s.includes('vr-house-layout')) return void F.openText(s, 'Pasted house'); if (!s && clipboard.what) return void paste(); say(s.trim() ? 'What you pasted is not a house code.' : 'Nothing to paste.', true);
});
addEventListener('dragover', e => { if (e.dataTransfer?.types.includes('Files')) e.preventDefault(); }); addEventListener('drop', e => { const f = e.dataTransfer?.files[0]; if (f) { e.preventDefault(); F.openFile(f); } });

const startNew = () => F.startDialog(pasteFromVRChat);
// ---------- start ----------
F.startMemory(); const before = F.recent()[0]; let restored = false; if (before) { try { restored = F.reopen(before); } catch (e) { console.warn('restore', e); } } if (!restored) St.open(St.EMPTY);
topBar(); rail(); checkButtons(); statusBar(); eyes(); plan = createPlan(canvas, { overlay }); createInspector($('inspector'));
library = createLibrary($('library'), { scale, drop: (what, x, y) => { const id = H.placePiece(what, ...worldAt(x, y)); if (id) { setTool('select'); select(id); canvas.focus({ preventScroll: true }); } } });
on('library', showLibrary); on('tool', () => { markTool(); if (store.tool.name === 'furniture' && small.matches) showLibrary(false); }); on('say', m => { hint(m.text, m.bad); if (m.bad || small.matches) toast(m.text, { bad: m.bad }); });
on('sel', () => { hint(); document.body.classList.toggle('has-sel', store.sel.size > 0); }); on('open', () => { $('name').value = store.name; if (store.analysis) toggle(store.analysis); hint(); }); on('name', () => { $('name').value = store.name; document.title = `${store.name} - House Builder`; }); on('fit', () => requestAnimationFrame(() => { plan.fit(); view3d?.fit(); }));
on('saved', ok => { $('saved').textContent = ok ? 'Saved here' : ''; $('saved').title = 'Kept in this browser. Save file makes a copy of your own.'; });
const afterDoc = () => { $('undo').disabled = !store.undo.length; $('redo').disabled = !store.redo.length; storeys(); grids(); count(); if (store.analysis) { clearTimeout(wait); check.run++; check.busy = true; tabs(); wait = setTimeout(runCheck, 350); } }; on('doc', afterDoc);
let units = store.units, levelWas = store.level; on('view', () => { showMode(); storeys(); if (units !== store.units) { units = store.units; grids(); toolOptions(); } $('units').textContent = store.units === 'm' ? 'm' : 'ft'; if (check.result && (levelWas !== store.level || units !== store.units)) panel(); levelWas = store.level; });
$('side').prepend(el('button.sheethandle', { type: 'button', 'aria-label': 'Show or hide the properties', onclick: () => sheet(!document.body.classList.contains('side-open')) }, el('i'), el('span', null, 'Properties')));
document.body.classList.toggle('library-open', !narrow.matches && page.library !== false); $('name').value = store.name; document.title = `${store.name} - House Builder`; store.mode = small.matches ? '2d' : page.mode ?? '2d'; theme(); markTool(); afterDoc(); tabs(); emit('view'); requestAnimationFrame(() => plan.fit());
window.editor = { store, St, K, plan, get view3d() { return view3d; }, check, actionsFor, act, checkedCode, readCode, H, F, scale, clipboard, starters };
if (!restored) startNew();
