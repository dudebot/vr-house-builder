// Properties at the right: of what is selected, or of the whole house when nothing is.
import * as K from '../kernel.js';
import { store, rec, list, levels, along, run, set, setHouse, on, select, emit, say } from './store.js';
import * as H from './house.js';
import { el, icon, length, area, lengthField, toast, menuBox, popup } from './ui.js';
import { actionsFor, lookItems, sizeItems, swingItems, changeType, setStyle, useItems } from './actions.js';
import { nameOf, OPENINGS, USES, levelName, styles, presets, openingStyles } from './catalog.js';
const { HBSchema: S, HBRoom, HBPlace, HBStore } = K;

let root, was = '';
export function createInspector(element) { root = element; for (const e of ['sel', 'doc', 'view', 'name']) on(e, () => draw()); draw(); }
export function draw(force = false) {
  const key = [store.version, [...store.sel], store.level, store.units, store.name, ...Object.values(store.layers)].join(); if (!force && key === was) return; was = key;
  const f = document.activeElement?.dataset?.field, top = root.scrollTop, l = [...store.sel].map(i => rec(i)).filter(Boolean); root.replaceChildren(...(l.length ? things(l) : house()).flat(9).filter(Boolean)); if (f) root.querySelector(`[data-field="${f}"]`)?.focus({ preventScroll: true }); root.scrollTop = l.length ? 0 : top;
}
const head = (title, sub, pic) => el('div.panelhead', null, pic, el('div', null, el('h2', null, title), sub && el('p', null, sub))), sec = (title, ...kids) => el('section', null, title && el('h3', null, title), ...kids), row = (...k) => el('div.row', null, ...k);
const same = (l, f) => l.every(r => r[f] === l[0][f]);
function choice(label, options, value, go, id) { const s = el('select', { 'aria-label': label, onchange: () => go(+s.value) }, value === null && el('option', { value: '', disabled: true, selected: true }, 'Mixed'), options.map(([v, t]) => el('option', { value: v, selected: v === value }, t))); s.dataset.field = id ?? label; return el('label.field', null, el('span', null, label), s); }
const shared = (l, f, label, go, small = true) => lengthField(label, l[0][f], go, { small, mixed: !same(l, f), id: f });

function buttons(l) {
  const ids = l.map(r => r.id), use = actionsFor(ids).filter(a => a !== '-' && !a.sub && ['door', 'window', 'turn', 'flip', 'duplicate', 'same', 'delete', 'role', 'inner', 'outer', 'towall', 'furnish', 'selectroom'].includes(a.id));
  return el('div.actions', null, use.map(a => el('button' + (a.danger ? '.danger' : ''), { type: 'button', title: a.label + (a.key ? ` (${a.key})` : ''), onclick: () => a.run() }, icon(a.icon, 18), el('span', null, { door: 'Door', window: 'Window', role: l[0].role ? 'Make inner' : 'Make outer', towall: 'To wall', inner: 'Inner', outer: 'Outer', flip: l[0].kind === S.K_OPENING ? 'Flip' : 'Turn around' }[a.id] ?? a.label))));
}
const tiles = (label, items) => items.length > 1 && sec(label, el('div.tiles', { role: 'group', 'aria-label': label }, items.map(i => el('button', { type: 'button', 'aria-pressed': String(!!i.on), title: i.label, onclick: i.run }, i.picture, el('span', null, i.label)))));
const chips = (label, items) => items.length > 1 && sec(label, el('div.sizes', { role: 'group', 'aria-label': label }, items.map(i => el('button.chip', { type: 'button', 'aria-pressed': String(!!i.on), title: i.note ?? '', onclick: i.run }, i.label))));

function things(l) {
  const r = l[0], ids = l.map(x => x.id), kinds = new Set(l.map(x => x.kind));
  if (kinds.size > 1) { const count = {}; for (const x of l) { const n = nameOf(x); count[n] = (count[n] ?? 0) + 1; } return [head(`${l.length} things`, null), buttons(l), sec('Selected', el('ul.plain', null, Object.entries(count).map(([n, c]) => el('li', null, el('button.link', { type: 'button', onclick: () => select(l.filter(x => nameOf(x) === n).map(x => x.id)) }, n), el('span', null, c)))))]; }
  const title = l.length === 1 ? nameOf(r) : H.many(l.length, same(l, 'type') || r.kind === S.K_WALL ? (r.kind === S.K_WALL ? 'wall' : nameOf(r).toLowerCase()) : r.kind === S.K_OPENING ? 'opening' : 'piece'), sub = r.auto && l.length === 1 ? 'Drawn automatically. Editing it by hand keeps it.' : levels().length > 1 ? levelName(r.level) : null;
  const make = { [S.K_WALL]: wall, [S.K_OPENING]: opening, [S.K_FURNITURE]: piece, [S.K_STAIR]: stairs, [S.K_FLOOR]: floor, [S.K_ROOM]: room }[r.kind] ?? line; return [head(title, sub), buttons(l), make(l, ids)];
}
function wall(l, ids) {
  const r = l[0], a = along(r), one = l.length === 1, straight = Math.abs(a.ux) < 1e-6 ? 'x' : Math.abs(a.uy) < 1e-6 ? 'y' : null, sum = l.reduce((n, w) => n + along(w).len, 0);
  const moved = v => { const d = v - (straight === 'x' ? r.x0 : r.y0); return run('Wall moved', (t, ops) => HBRoom.MoveWall(t, ops, r.id, Math.round(straight === 'x' ? d * a.nx : d * a.ny))); };
  const long = v => run('Wall length changed', (t, ops) => { const end = c => HBRoom.MoveWallEnd(t, ops, r.id, c, c ? r.x0 + a.ux * v : r.x1 - a.ux * v, c ? r.y0 + a.uy * v : r.y1 - a.uy * v), c = end(1); if (!c) return c; ops[0] = 0; return end(0); });
  return [sec('Size', one ? lengthField('Length', a.len, long, { id: 'len', title: 'From middle to middle of the walls at its ends' }) : el('p.fact', null, 'Together ', el('b', null, length(sum))), row(shared(l, 'height', 'Height', v => set(ids, { height: v }, 'Wall height changed'), false), shared(l, 'thickness', 'Thickness', v => set(ids, { thickness: v }, 'Wall thickness changed')))),
    sec('Kind', choice('Wall is', [[1, 'Outer'], [0, 'Inner']], same(l, 'role') ? r.role : null, v => set(ids, { role: v }, 'Kind of wall changed'), 'role')), one && straight && sec('Position', lengthField(straight === 'x' ? 'From left (X)' : 'From below (Y)', straight === 'x' ? r.x0 : r.y0, moved, { id: 'pos', title: 'Walls that touch it come along' })), one && holes(r)];
}
function holes(w) { const l = list(S.K_OPENING, w.level).filter(o => o.wall === w.id); return l.length > 0 && sec('In this wall', el('ul.plain', null, l.map(o => el('li', null, el('button.link', { type: 'button', onclick: () => select(o.id) }, nameOf(o)), el('span', null, length(o.width, true)))))); }
function opening(l, ids) {
  const r = l[0], one = l.length === 1, len = Math.floor(along(rec(r.wall)).len), shape = (w, s, h, text) => { const g = l.length > 1 ? H.newGroup() : 0; for (const id of ids) run(text, (t, ops) => HBPlace.OpeningShape(t, ops, id, w, s, h), g); }, sametype = same(l, 'type');
  return [sec('Size', row(shared(l, 'width', 'Width', v => shape(v, -1, 0, 'Width changed')), shared(l, 'height', 'Height', v => shape(0, -1, v, 'Height changed'))), l.every(o => o.type === S.OP_WINDOW) && shared(l, 'sill', 'Sill above floor', v => shape(0, Math.max(0, v), 0, 'Sill changed'))),
    one && sec('Place in the wall', row(lengthField('From one end', r.offset, v => set(r.id, { offset: v }, 'Moved'), { id: 'offset' }), lengthField('From the other', len - r.offset - r.width, v => set(r.id, { offset: len - r.width - v }, 'Moved'), { id: 'offset2' })), el('button.quiet', { type: 'button', onclick: () => set(r.id, { offset: Math.round((len - r.width) / 2) }, 'Centred in the wall') }, 'Centre in the wall')),
    one && sec('Kind', choice('This is a', OPENINGS.map((n, i) => [i, n]), r.type, v => changeType(r, v), 'type')), one && r.type < S.OP_WINDOW && tiles('Swing', swingItems(r)), sametype && tiles('Look', lookItems(ids, { ...r, style: same(l, 'style') ? r.style : -1 }))];
}
function piece(l, ids) {
  const r = l[0], one = l.length === 1, size = (w, d, h) => { const g = l.length > 1 ? H.newGroup() : 0; for (const id of ids) run('Size changed', (t, ops) => HBPlace.FurnitureSize(t, ops, id, w, d, h), g); };
  const put = f => { if (set(r.id, f, 'Moved')) { const n = rec(r.id); if (HBPlace.Blocked(store.table, n.level, n.id, n.type, n.x, n.y, n.facing, n.width, n.depth, n.height)) toast('Moved. It now stands in something else.'); } };
  const rot = el('input', { type: 'number', value: same(l, 'facing') ? r.facing : '', step: 15, min: 0, max: 345, 'aria-label': 'Faces, in degrees', title: 'Steps of 15 degrees. 0 looks right, 90 up' }); rot.dataset.field = 'facing'; rot.onchange = () => set(ids, { facing: ((Math.round(rot.value / 15) * 15) % 360 + 360) % 360 }, 'Turned'); rot.onkeydown = e => e.stopPropagation();
  return [sec('Size', row(shared(l, 'width', 'Width', v => size(v, 0, 0)), shared(l, 'depth', 'Depth', v => size(0, v, 0)), shared(l, 'height', 'Height', v => size(0, 0, v)))), same(l, 'type') && chips('Usual sizes', sizeItems(ids, same(l, 'width') && same(l, 'depth') ? r : { ...r, width: -1 })), same(l, 'type') && tiles('Look', lookItems(ids, { ...r, style: same(l, 'style') ? r.style : -1 })),
    sec('Position', one && row(lengthField('X', r.x, v => put({ x: v }), { id: 'x', title: 'Middle of the piece, to the right' }), lengthField('Y', r.y, v => put({ y: v }), { id: 'y', title: 'Middle of the piece, upwards on the plan' })), el('label.field', null, el('span', null, 'Faces (degrees)'), rot)), one && clear(r)];
}
/// Free floor in front of a piece: the number designers look for first.
function clear(r) {
  const c = HBStore.Cos(r.facing), s = HBStore.Sin(r.facing); let d = 0; for (; d < 3000; d += 50) { const n = d + 50; if (HBPlace.Blocked(store.table, r.level, r.id, r.type, r.x + c * (r.depth + n) / 2, r.y + s * (r.depth + n) / 2, r.facing, Math.max(100, r.width - 40), n, r.height)) break; }
  return sec('Room around it', el('p.fact', null, 'Free in front ', el('b', null, d >= 3000 ? 'over ' + length(3000) : d ? 'about ' + length(d) : 'none')));
}
function stairs(l, ids) { const r = l[0], n = (k, label, lo, hi) => { const i = el('input', { type: 'number', value: r[k], min: lo, max: hi, 'aria-label': label }); i.dataset.field = k; i.onchange = () => set(ids, { [k]: +i.value }, 'Stairs changed'); i.onkeydown = e => e.stopPropagation(); return el('label.field', null, el('span', null, label), i); }, rise = K.HBGeom.StairRise(store.table, HBStore.Find(store.table, r.id)); return [sec('Size', row(shared(l, 'width', 'Width', v => set(ids, { width: v }, 'Stairs changed')), shared(l, 'run', 'Length', v => set(ids, { run: v }, 'Stairs changed'), false)), n('steps', 'Steps', 2, 40)), sec('Comfort', el('p.fact', null, 'Each step rises ', el('b', null, length(rise / r.steps, true))), el('p.fact', null, 'Each tread is ', el('b', null, length(r.run / Math.max(1, r.steps - 1), true))))]; }
const floor = (l, ids) => { const r = l[0]; return [sec('Size', l.length === 1 && [row(lengthField('Width', r.x1 - r.x0, v => set(r.id, { x1: r.x0 + v }, 'Floor changed'), { id: 'fw' }), lengthField('Depth', r.y1 - r.y0, v => set(r.id, { y1: r.y0 + v }, 'Floor changed'), { id: 'fd' }))], el('p.fact', null, 'Area ', el('b', null, area(l.reduce((n, f) => n + (f.x1 - f.x0) * (f.y1 - f.y0), 0))))), sec('Kind', choice('This is', [[0, 'Solid floor'], [1, 'Hole in the floor']], same(l, 'type') ? r.type : null, v => set(ids, { type: v }, 'Floor changed'), 'ftype'))]; };
function room(l) { const r = l[0], q = H.roomAt(r.x, r.y, r.level); return [sec('Room', choice('Used as', USES.map((n, i) => [i, n]).slice(1), r.use, v => set(r.id, { use: v }, `Room is now: ${USES[v]}`), 'use'), q && el('p.fact', null, 'Area ', el('b', null, area(q.area))))]; }
function line(l) { const r = l[0]; return [sec('Position', el('p.fact', null, r.kind === S.K_ELECTRICAL && r.type ? ['Above the floor ', el('b', null, length(r.z0, true))] : ['Length ', el('b', null, length(l.reduce((n, p) => n + Math.hypot(p.x1 - p.x0, p.y1 - p.y0, p.z1 - p.z0), 0)))]), r.kind === S.K_ELECTRICAL && el('p.fact', null, 'Circuit ', el('b', null, same(l, 'circuit') ? r.circuit : 'several')))]; }

// ---------- the whole house ----------
function house() {
  const all = levels(), rooms = H.rooms(), here = H.floorArea(store.level), total = all.reduce((n, l) => n + H.floorArea(l.id), 0), notes = H.advice(), l = rec(store.level), t = store.table, n = (k, f = () => true) => all.reduce((c, v) => c + list(k, v.id).filter(f).length, 0);
  const empty = !n(S.K_WALL) && !n(S.K_FURNITURE); const counts = [['wall', n(S.K_WALL)], ['door', n(S.K_OPENING, o => o.type !== S.OP_WINDOW)], ['window', n(S.K_OPENING, o => o.type === S.OP_WINDOW)], ['piece', n(S.K_FURNITURE)], ['stair', n(S.K_STAIR)]].filter(c => c[1]);
  return [head('This house', empty ? 'Nothing built yet' : counts.map(([w, c]) => H.many(c, w)).join(', ')),
    empty && el('div.firststep', null, el('p', null, 'Press Room and drag from corner to corner on the plan. Or give a size here.')), empty && bySize(),
    !empty && el('div.totals', null, el('div', null, el('b', null, area(total)), el('span', null, all.length > 1 ? 'all floors' : 'floor area')), all.length > 1 && el('div', null, el('b', null, area(here)), el('span', null, levelName(store.level).toLowerCase()))),
    rooms.length > 0 && sec('Rooms', el('ul.rooms', null, rooms.map(r => { const b = el('button.roomname', { type: 'button', title: 'What this room is for', 'aria-label': `${r.name}, change what it is for`, 'aria-haspopup': 'true' }, r.name, icon('down', 14)); b.onclick = () => popup(menuBox(useItems(r), { label: 'Room use' }), { rect: b.getBoundingClientRect() }, { anchor: b, focus: true }); return el('li', null, b, el('i', { style: `width:${Math.max(3, Math.round(r.area / rooms[0].area * 100))}%` }), el('span', null, area(r.area))); }))),
    sec(levelName(store.level), row(lengthField('Room height', l.height, v => H.setLevel(l.id, { height: v }), { id: 'lh' }), lengthField('Floor thickness', l.floorDepth, v => H.setLevel(l.id, { floorDepth: v }), { small: true, id: 'ld' }))),
    sec('North', north(t[S.NORTH])),
    !empty && sec(notes.length ? `Worth a look (${notes.length})` : 'Checks', notes.length ? el('ul.notes', null, notes.slice(0, 30).map(a => el('li', null, a.id ? el('button', { type: 'button', onclick: () => H.show(a.id) }, el('b', null, a.what), a.text) : el('p', null, el('b', null, a.what), a.text)))) : el('p.fact.good', null, icon('check', 18), 'No loose ends found.')), !empty && bySize()];
}
/// A dial for true north. The degrees count counter-clockwise from the top of the plan, as in the file.
function north(deg) {
  const input = el('input', { type: 'number', value: (360 - deg) % 360, min: 0, max: 359, step: 5, 'aria-label': 'North, degrees clockwise from the top of the plan' }), dial = el('div.dial', { title: 'Drag to turn north' }); input.dataset.field = 'north'; dial.innerHTML = '<svg viewBox="-50 -50 100 100" width="76" height="76" aria-hidden="true"><circle r="46"/><path class="ticks" d="M0-46V-40M46 0H40M0 46V40M-46 0H-40"/><g><path class="needle" d="M0-34 9 8 0 2-9 8z"/><text y="28" text-anchor="middle">N</text></g></svg>';
  const g = dial.querySelector('g'), show = a => { g.style.transform = `rotate(${a}deg)`; input.value = a; }; show((360 - deg) % 360); const save = a => setHouse({ north: (360 - ((Math.round(a) % 360) + 360) % 360) % 360 }, 'North turned'); input.onchange = () => save(+input.value); input.onkeydown = e => e.stopPropagation(); let a = 0;
  dial.onpointerdown = e => { dial.setPointerCapture(e.pointerId); dial.onpointermove(e); }; dial.onpointermove = e => { if (!dial.hasPointerCapture(e.pointerId)) return; const r = dial.getBoundingClientRect(); a = Math.atan2(e.clientX - r.left - r.width / 2, -(e.clientY - r.top - r.height / 2)) * 180 / Math.PI; a = ((Math.round(a / 5) * 5) + 360) % 360; show(a); }; dial.onpointerup = () => save(a);
  return el('div.north', null, dial, el('div', null, el('label.field', null, el('span', null, 'Degrees'), input), el('p.fact', null, 'Sun, wind and feng shui directions use it.')));
}
/// A room typed in, for the keyboard and for exact sizes.
function bySize() {
  const v = { w: 4000, d: 3500 }, f = el('form', null, row(lengthField('Width', v.w, x => { v.w = x; }, { id: 'rw' }), lengthField('Depth', v.d, x => { v.d = x; }, { id: 'rd' })), el('button.quiet', { type: 'submit' }, icon('plus', 16), 'Add this room')); f.onsubmit = e => { e.preventDefault(); for (const i of f.querySelectorAll('input')) i.onchange(); H.roomBySize(v.w, v.d); }; return sec('Room by size', f, el('p.fact', null, 'Inside measure. It joins the right side of the house.'));
}
