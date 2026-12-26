// What the hand does. With the Select tool nothing is ever made: a click chooses, a drag moves or draws a selection rectangle.
// Everything is tried on a copy first (p.show is that copy, painted instead of the house) and put in place once, when the button comes up.
import * as K from '../../kernel.js';
import { store, select, hover, setTool, emit, say, commit, newGroup } from '../store.js';
import { stack, movable, within, handles } from './hit.js';
import * as M from './moves.js';
import { alignBox, alignPoint, wallPoint, startPoint, tapePoint, around, step, round } from './snap.js';
import { graph, wallOf, toWall } from './graph.js';
import { box, roomAt, USE_NAMES } from './rooms.js';
import { footprint, floorPoly } from './draw.js';
import { fmt, fmtArea, parse } from './dims.js';
const { HBSchema: S, HBStore, HBPlace, HBRoom, HBEdit, HBTools, HBRules } = K, NAMES = ['', 'Floor', 'Wall', 'Opening', 'Floor', 'Stairs', 'Furniture', 'Device', 'Pipe', 'Room name'];
const DRAWS = new Set(['room', 'wall', 'floor', 'hole', 'measure']), PLACES = new Set(['door', 'window', 'furniture', 'stair', 'label']);

export function createTools(p) {
  const t = () => store.table, tol = () => (p.touch ? 16 : 9) / p.v.scale, fine = () => step(t(), p.v.scale), kind = id => t()[HBStore.Find(t(), id) + S.KIND];
  let g = null, busy = false, last = null; // g: the gesture going on; last: where the last click was, so another one there takes what lies underneath
  const clear = () => { p.show = null; p.lines = []; p.gaps = []; p.dims = []; p.tag = null; p.band = null; };

  /// Shows what a plan would do. A refused one leaves the last good one standing and says why at the pointer.
  function show(r, { text = '', from = null, ids = null, draft = null } = {}) {
    if (r.ok) { p.show = { table: r.table, ids: new Set(ids ?? fresh(r)), draft }; p.tag = r.why ? { text: r.why, bad: true } : text ? { text } : null; if (from) from.good = r; }
    else if (r.why) { p.tag = { text: r.why, bad: true }; if (from?.good) p.show = { table: from.good.table, ids: new Set(ids ?? fresh(from.good)) }; else p.show = draft ? { table: t(), ids: new Set(), draft } : null; }
    else { p.show = draft ? { table: t(), ids: new Set(), draft } : null; p.tag = text ? { text } : null; if (from) from.good = null; } // back where it was
    if (from) from.why = r.why; return r;
  }
  const fresh = r => { const out = []; for (let i = t()[S.NEXT_ID]; i < r.table[S.NEXT_ID]; i++) if (HBStore.Find(r.table, i) >= 0) out.push(i); return out; };
  /// Puts a plan in place: one step to undo, however many batches it takes. Gives the ids it made, or null.
  function keep(r, text, group = 0) {
    if (!r?.ok) return null; const made = fresh(r); if (r.batches.length > 1 && !group) group = newGroup(); busy = true; let ok = true; for (const b of r.batches) if (!(ok = commit(b, text, group) !== null)) break; busy = false; return ok ? made : null;
  }

  // ---------- what is under the pointer ----------
  const under = (x, y) => stack(p.v, t(), store.level, x, y, store.layers, p.labels, p.touch);
  const handleAt = (x, y) => store.tool.name === 'select' && store.sel.size === 1 ? p.handles.filter(h => Math.hypot(h.x - x, h.y - y) <= (h.reach ?? 9) * (p.touch ? 2.2 : 1)).sort((a, b) => Math.hypot(a.x - x, a.y - y) - Math.hypot(b.x - x, b.y - y))[0] : null;
  function pick(x, y, alt) { // the next thing underneath, for Alt or a second click at the same place
    const all = under(x, y), here = all.filter(id => kind(id) !== S.K_FLOOR || t()[HBStore.Find(t(), id) + S.FL_TYPE] === S.FLOOR_VOID), list = here.length ? alt ? all : here : all; if (!list.length) return 0;
    const again = last && Math.hypot(last.x - x, last.y - y) < 5 && list.includes(last.id) && store.sel.has(last.id) && performance.now() - last.time > 350; return alt || again ? list[(list.indexOf(last && Math.hypot(last.x - x, last.y - y) < 5 ? last.id : -1) + 1) % list.length] : list[0];
  }
  function click(x, y, e) {
    const id = pick(x, y, e.altKey), [mx, my] = p.v.toWorld(x, y); last = { x, y, id, time: performance.now() };
    const floor = id && !e.altKey && kind(id) === S.K_FLOOR && t()[HBStore.Find(t(), id) + S.FL_TYPE] === S.FLOOR_SOLID; // bare floor is a place, not a thing; Alt takes the slab itself
    if (e.shiftKey || e.ctrlKey || e.metaKey) { if (id && !floor) select(id, true); return; } select(floor ? [] : id); const r = p.canvas.getBoundingClientRect(); emit('menu', { x: r.left + x, y: r.top + y, id: floor ? 0 : id, at: [Math.round(mx), Math.round(my)] });
  }

  // ---------- moving ----------
  const boxOf = (table, id) => box(footprint(table, HBStore.Find(table, id)));
  /// Makes align() for M.furnitureTo: raw place in, lined-up place out. Remembers its lines for painting.
  const aligner = (id, free) => (x, y, rot, w, d, wall) => {
    const table = t(), c = Math.abs(HBStore.Cos(rot)), s = Math.abs(HBStore.Sin(rot)), hx = (c * d + s * w) / 2, hy = (s * d + c * w) / 2, size = fine(); p.lines = []; p.gaps = [];
    if (free) return { x: round(x, 10), y: round(y, 10) }; const axes = wall ? Math.abs(wall.ux) > 0.999 ? 'x' : Math.abs(wall.uy) > 0.999 ? 'y' : '' : 'xy', a = alignBox(table, store.level, new Set([id]), { x0: x - hx, y0: y - hy, x1: x + hx, y1: y + hy }, tol() * 0.9, axes); p.lines = a.lines; p.gaps = a.gaps;
    return { x: a.dx !== null ? x + a.dx : axes.includes('x') ? round(x, size) : x, y: a.dy !== null ? y + a.dy : axes.includes('y') ? round(y, size) : y };
  };
  const notes = (table, id) => { p.dims = around(table, store.level, id); };
  function startMove(ids, x, y) {
    const [mx, my] = p.v.toWorld(x, y), o = HBStore.Find(t(), ids[0]); g = { type: 'move', ids, x: mx, y: my, good: null, x0: t()[o + S.X0], y0: t()[o + S.Y0] };
    if (ids.length === 1 && kind(ids[0]) === S.K_FURNITURE) { // a piece with its back to a wall looks for the next wall; one that stands beside a wall on purpose keeps the way it looks
      const T = t(), rot = T[o + S.U_ROT], near = M.backWall(T, store.level, T[o + S.U_TYPE], g.x0, g.y0, T[o + S.U_D], 260); g.magnet = !near || near.rot === rot; g.rot = rot;
    }
  }
  function move(x, y, e) {
    const [mx, my] = p.v.toWorld(x, y), dx = mx - g.x, dy = my - g.y, ids = g.ids, T = t(), size = fine(); p.lines = []; p.gaps = []; p.dims = [];
    if (ids.length > 1) {
      const one = ids.filter(id => [S.K_FURNITURE, S.K_STAIR].includes(kind(id))).map(id => boxOf(T, id)), w = ids.filter(id => kind(id) === S.K_WALL).map(id => { const q = graph(T, store.level).byId.get(id); return { x0: Math.min(q.x0, q.x1), y0: Math.min(q.y0, q.y1), x1: Math.max(q.x0, q.x1), y1: Math.max(q.y0, q.y1) }; }), all = [...one, ...w]; let ax = round(dx, size), ay = round(dy, size);
      if (e.shiftKey) Math.abs(dx) > Math.abs(dy) ? ay = 0 : ax = 0; else if (all.length && !w.length) { const b = { x0: Math.min(...all.map(q => q.x0)) + dx, y0: Math.min(...all.map(q => q.y0)) + dy, x1: Math.max(...all.map(q => q.x1)) + dx, y1: Math.max(...all.map(q => q.y1)) + dy }, a = alignBox(T, store.level, new Set(ids), b, tol() * 0.9); if (a.dx !== null) ax = dx + a.dx; if (a.dy !== null) ay = dy + a.dy; p.lines = a.lines; p.gaps = a.gaps; }
      return show(M.moveAll(T, ids, ax, ay), { from: g, ids, text: `${fmt(Math.hypot(ax, ay), store.units)}` });
    }
    const id = ids[0], o = HBStore.Find(T, id), k = T[o + S.KIND]; let r;
    if (k === S.K_FURNITURE) r = M.furnitureTo(T, id, g.x0 + dx, g.y0 + dy, { rot: g.rot, magnet: g.magnet && !e.shiftKey, align: aligner(id, e.shiftKey) });
    else if (k === S.K_WALL) {
      const w = graph(T, store.level).byId.get(id);
      if (M.alone(T, id)) { const a = alignPoint(T, store.level, new Set([id]), w.x0 + dx, w.y0 + dy, tol() * 0.8), ax = a.onX ? a.x - w.x0 : round(dx, size), ay = a.onY ? a.y - w.y0 : round(dy, size); p.lines = a.lines; r = M.plan(T, M.wallTo(id, w.x0 + ax, w.y0 + ay, w.x1 + ax, w.y1 + ay)); const bad = r.ok && M.clash(T, r.table, [id]); if (bad) r = { ok: false, why: HBRules.Text(bad) }; }
      else {
        let d = dy * w.ux - dx * w.uy; const axis = Math.abs(w.ux) < 0.001 ? 'x' : Math.abs(w.uy) < 0.001 ? 'y' : '';
        if (axis && !e.shiftKey) { const sign = axis === 'x' ? -Math.sign(w.uy) : Math.sign(w.ux), from = axis === 'x' ? w.x0 : w.y0, a = alignPoint(T, store.level, touching(T, id), axis === 'x' ? from + d * sign : w.x0, axis === 'y' ? from + d * sign : w.y0, tol() * 0.7, axis), to = (axis === 'x' ? a.onX : a.onY) ? a[axis] : round(from + d * sign, size); d = (to - from) * sign; p.lines = a.lines; } else d = round(d, e.shiftKey ? 10 : size);
        r = M.plan(T, M.wallBy(id, d));
      }
    } else if (k === S.K_OPENING) { const w = wallOf(T, HBStore.Find(T, T[o + S.O_WALL])), s = toWall(w, g.x, g.y).s, c = T[o + S.O_OFFSET] + T[o + S.O_WIDTH] / 2 - s; r = M.plan(T, (t, ops) => HBPlace.OpeningMove(t, ops, id, mx + w.ux * c, my + w.uy * c)); }
    else if (k === S.K_STAIR) r = M.plan(T, (t, ops) => HBPlace.StairMove(t, ops, id, g.x0 + dx, g.y0 + dy, -1));
    else if (k === S.K_ELECTRICAL) r = M.plan(T, (t, ops) => HBPlace.DeviceMove(t, ops, id, g.x0 + dx, g.y0 + dy, t[o + S.R_Z0]));
    else if (k === S.K_ROOM) r = M.plan(T, M.put(id, { [S.X0]: g.x0 + dx, [S.Y0]: g.y0 + dy }));
    else { const ax = round(dx, size), ay = round(dy, size); r = M.moveAll(T, [id], ax, ay); }
    show(r, { from: g, ids: [id] }); const table = p.show?.table ?? T; notes(table, id);
  }
  /// The walls that stretch along with a wall: their ends move, so nothing should line up with them.
  const touching = (T, id) => new Set([id, ...graph(T, store.level).edges.filter(e => [e.a, e.b].some(h => h.from.out.some(q => q.e.w.id === id))).map(e => e.w.id)]);

  // ---------- handles ----------
  function pull(x, y, e) {
    const [mx, my] = p.v.toWorld(x, y), T = t(), id = g.id, o = HBStore.Find(T, id), size = fine(), n = g.name; p.lines = []; p.gaps = []; p.dims = []; let r, text = '';
    if (n === 'slide') { g.ids = [id]; g.x ??= mx; g.y ??= my; return move(x, y, e); }
    if (n === 'end0' || n === 'end1') {
      const w = graph(T, store.level).byId.get(id), i = +n[3], fx = i ? w.x0 : w.x1, fy = i ? w.y0 : w.y1, joined = graph(T, store.level).edges.some(q => q.w.id === id && (i ? q.s1 === w.len && q.b.from.out.length > 1 : q.s0 === 0 && q.a.from.out.length > 1));
      let q; if (joined) { const a = alignPoint(T, store.level, touching(T, id), mx, my, tol() * 0.7); q = { x: a.onX ? a.x : round(mx, size), y: a.onY ? a.y : round(my, size), lines: a.lines }; } else q = wallPoint(without(T, id), store.level, fx, fy, mx, my, tol(), size, e.shiftKey); p.lines = q.lines;
      r = M.wallEnd(T, id, i, q.x, q.y);
    } else if (n === 'open0' || n === 'open1') { const w = wallOf(T, HBStore.Find(T, T[o + S.O_WALL])); r = M.plan(T, (t, ops) => HBPlace.OpeningResize(t, ops, id, +n[4], toWall(w, mx, my).s)); }
    else if (n === 'turn') { const a = Math.atan2(my - T[o + S.Y0], mx - T[o + S.X0]) * 180 / Math.PI, rot = (Math.round(a / 15) * 15 + 720) % 360; text = `${rot}\u00B0`; r = kind(id) === S.K_STAIR ? M.plan(T, (t, ops) => HBPlace.StairMove(t, ops, id, t[o + S.X0], t[o + S.Y0], rot)) : M.furnitureTurn(T, id, rot); }
    else if (n.startsWith('corner')) { const i = +n[6], a = alignPoint(T, store.level, new Set(), mx, my, tol()), q = { x: a.onX ? a.x : round(mx, size), y: a.onY ? a.y : round(my, size) }, c = floorPoly(T, o)[(i + 2) % 4]; p.lines = a.lines; r = M.plan(T, M.put(id, { [S.X0]: Math.min(q.x, c.x), [S.Y0]: Math.min(q.y, c.y), [S.X1]: Math.max(q.x, c.x), [S.Y1]: Math.max(q.y, c.y) })); }
    else r = M.furnitureSize(T, id, n, mx, my, Math.max(10, size));
    show(r, { from: g, ids: [id], text }); if (n.startsWith('open')) notes(p.show?.table ?? T, id);
  }
  const without = (T, id) => { const c = T.slice(); HBStore.Delete(c, id); c[S.REVISION]++; return c; };

  // ---------- things that are placed with a click ----------
  /// The plan for the tool at a point; used while hovering and again when the button comes up.
  function placed(mx, my, e) {
    const T = t(), k = store.tool, level = store.level;
    if (k.name === 'furniture') return M.furnitureNew(T, level, k, mx, my, { rot: k.rot ?? null, open: 270, magnet: !e?.ctrlKey && !e?.metaKey, align: aligner(0, e?.ctrlKey) });
    if (k.name === 'stair') return M.plan(T, (t, ops) => HBPlace.Stair(t, ops, level, g?.way ? g.way.x : mx, g?.way ? g.way.y : my, g?.way ? g.way.dir : -1));
    if (k.name === 'label') { const r = roomAt(T, level, mx, my); if (!r) return { ok: false, why: 'Point into a room with walls all round.' }; p.room = r; return M.plan(T, r.tagId ? M.put(r.tagId, { [S.T_USE]: k.use ?? 0 }) : (t, ops) => { const q = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_ROOM, level); ops.set([Math.round(r.x), Math.round(r.y), k.use ?? 0], q + S.F); }); }
    const type = k.name === 'window' ? k.type ?? S.OP_WINDOW : k.type ?? -1, look = (t, ops, code) => { if (!code) ops[2 + S.O_STYLE] = k.style ?? 0; return code; };
    if (g?.span) return M.plan(T, (t, ops) => look(t, ops, HBPlace.OpeningSpan(t, ops, g.span.id, g.span.s, toWall(g.span, mx, my).s, 0, 0, type)));
    return M.plan(T, (t, ops) => HBPlace.OpeningAs(t, ops, level, mx, my, type, k.style ?? 0, k.width ?? 0, k.height ?? 0, k.sill ?? -1));
  }
  function aim(x, y, e) {
    const [mx, my] = p.v.toWorld(x, y); clear(); p.room = null; const r = placed(mx, my, e), ids = r.ok && store.tool.name !== 'label' ? fresh(r) : []; show(r, { ids, text: store.tool.name === 'label' && r.ok ? USE_NAMES[store.tool.use ?? 0] : '', draft: r.ok ? null : { type: 'spot', x: mx, y: my, what: store.tool, rot: store.tool.rot } });
    if (r.ok) for (const id of ids) if (r.table[HBStore.Find(r.table, id) + S.KIND] !== S.K_FLOOR) notes(r.table, id); if (r.ok && store.tool.name !== 'furniture') p.lines = p.gaps = []; return r;
  }
  function place(x, y, e) {
    const name = store.tool.name, r = aim(x, y, e); if (!r.ok) { say(r.why || 'That is there already.', true); return; }
    const what = { door: 'Door placed', window: 'Window placed', furniture: 'Furniture placed', stair: 'Stairs placed', label: 'Room named' }[name], made = keep(r, what), stay = e.shiftKey; clear();
    if (made && !stay) { setTool('select'); if (made.length) select(made.filter(id => kind(id) !== S.K_FLOOR)); } else if (stay) aim(x, y, e);
  }

  // ---------- things that are drawn ----------
  const say2 = (a, b) => `${fmt(Math.abs(b.x - a.x), store.units)} \u00D7 ${fmt(Math.abs(b.y - a.y), store.units)}`;
  function rect(x, y) { // room, floor, hole: from corner to corner
    const [mx, my] = p.v.toWorld(x, y), q = startPoint(t(), store.level, mx, my, tol(), fine()); clear(); p.lines = q.lines; if (!g) { p.show = { table: t(), ids: new Set(), draft: { type: 'dot', ...q } }; return; }
    g.b = q; const { a, b } = g, name = store.tool.name; if (Math.hypot(b.x - a.x, b.y - a.y) < 50) { p.show = { table: t(), ids: new Set(), draft: { type: 'dot', ...q } }; g.good = null; return; }
    const dx = Math.abs(b.x - a.x), dy = Math.abs(b.y - a.y), thin = name === 'room' && Math.min(dx, dy) < 400 && Math.max(dx, dy) >= 600; // a straight line is a wall
    if (thin) { const e = dx > dy ? { x: b.x, y: a.y } : { x: a.x, y: b.y }; g.good = null; show(M.wallNew(t(), store.level, a.x, a.y, e.x, e.y), { from: g, text: fmt(Math.max(dx, dy), store.units), draft: { type: 'line', a, b: e } }); return; }
    const r = M.plan(t(), (t, ops) => name === 'room' ? HBRoom.Room(t, ops, store.level, a.x, a.y, b.x, b.y) : HBRoom.Floor(t, ops, store.level, a.x, a.y, b.x, b.y, name === 'hole' ? S.FLOOR_VOID : S.FLOOR_SOLID)); g.good = null;
    show(r, { from: g, text: `${say2(a, b)}\n${fmtArea(Math.abs((b.x - a.x) * (b.y - a.y)), store.units)}`, draft: { type: 'rect', a, b, bad: !r.ok } });
  }
  function wall(x, y, e) {
    const [mx, my] = p.v.toWorld(x, y), T = t(); clear(); if (!g?.a) { const q = startPoint(T, store.level, mx, my, tol(), fine()); p.lines = q.lines; p.show = { table: T, ids: new Set(), draft: { type: 'dot', ...q } }; return; }
    let q = wallPoint(T, store.level, g.a.x, g.a.y, mx, my, tol(), fine(), e?.shiftKey); if (g.first && Math.hypot(g.first.x - mx, g.first.y - my) < tol() * 1.4) q = { ...g.first, on: true, lines: [] };
    const typed = g.typed ? parse(g.typed, store.units) : NaN, len = Math.hypot(q.x - g.a.x, q.y - g.a.y); if (typed > 0 && len > 0) q = { x: Math.round(g.a.x + (q.x - g.a.x) / len * typed), y: Math.round(g.a.y + (q.y - g.a.y) / len * typed), lines: [] };
    g.b = q; g.good = null; if (len < 1) { p.show = { table: T, ids: new Set(), draft: { type: 'dot', ...g.a } }; return; } p.lines = q.lines;
    const r = M.wallNew(T, store.level, g.a.x, g.a.y, q.x, q.y, store.tool.role), turn = (Math.round(Math.atan2(q.y - g.a.y, q.x - g.a.x) * 180 / Math.PI) + 360) % 360; show(r, { from: g, draft: { type: 'line', a: g.a, b: q, bad: !r.ok }, text: `${g.typed ? g.typed + (typed > 0 ? '  = ' + fmt(typed, store.units) : '') : fmt(Math.hypot(q.x - g.a.x, q.y - g.a.y), store.units)}${turn % 90 ? `  ${turn}\u00B0` : ''}` });
  }
  function wallDone(x, y, e) { // one piece of the chain is finished; the next starts where it ends
    wall(x, y, e); if (Math.hypot(...[0, 1].map(i => p.v.toScreen(g.a.x, g.a.y)[i] - p.v.toScreen(g.b.x, g.b.y)[i])) < 6) { g = null; clear(); return; } // a second click at the same spot ends it
    if (!g.good) { say(p.tag?.text || HBRules.Text(HBRules.NOTHING), true); return; } const { b, first } = g, made = keep(g.good, 'Wall built'), T = t(); if (!made) return; const closed = Math.hypot(first.x - b.x, first.y - b.y) < 60 || b.on; if (closed) { g = null; clear(); } else { const n = graph(T, store.level).nodes.find(q => Math.hypot(q.x - b.x, q.y - b.y) < 100) ?? b; g = { type: 'wall', a: { x: n.x, y: n.y }, first, typed: '', open: true }; wall(x, y, e); }
  }
  function tape(x, y, e) {
    const [mx, my] = p.v.toWorld(x, y); let q = tapePoint(t(), store.level, mx, my, tol()); clear(); if (g) { if (e?.shiftKey) q = Math.abs(q.x - g.a.x) > Math.abs(q.y - g.a.y) ? { x: q.x, y: g.a.y } : { x: g.a.x, y: q.y }; g.b = q; p.tape = { a: g.a, b: q }; } p.show = { table: t(), ids: new Set(), draft: { type: 'dot', ...q } };
  }

  // ---------- pointer ----------
  const api = {
    get active() { return !!g; }, get busy() { return busy; },
    down(x, y, e) {
      const name = store.tool.name;
      if (name === 'select') { const h = handleAt(x, y), [mx, my] = p.v.toWorld(x, y); if (h) g = { type: 'handle', id: [...store.sel][0], name: h.name, px: x, py: y, x: mx, y: my, icon: h.icon }; else { const id = pick(x, y, e.altKey), top = under(x, y).find(i => store.sel.has(i) && movable(t(), i)); g = { type: 'press', px: x, py: y, id: top ?? id }; } return; }
      if (PLACES.has(name)) { g = { type: 'place', px: x, py: y }; aim(x, y, e); if ((name === 'door' || name === 'window') && !p.touch) { const [mx, my] = p.v.toWorld(x, y), s = new Float64Array(1), o = HBTools.NearestWall(t(), store.level, mx, my, 700, s); if (o >= 0) g.wall = Object.assign(wallOf(t(), o), { s: s[0] }); } return; }
      if (name === 'measure') { if (g) return; const [mx, my] = p.v.toWorld(x, y), a = tapePoint(t(), store.level, mx, my, tol()); g = { type: 'tape', a, b: a, px: x, py: y }; p.tape = null; return; }
      if (name === 'wall') { if (!g) { const [mx, my] = p.v.toWorld(x, y), a = startPoint(t(), store.level, mx, my, tol(), fine()); g = { type: 'wall', a, first: a, typed: '', px: x, py: y }; } else { g.px = x; g.py = y; g.second = true; } wall(x, y, e); return; }
      if (!g) { const [mx, my] = p.v.toWorld(x, y), a = startPoint(t(), store.level, mx, my, tol(), fine()); g = { type: 'rect', a, b: a, px: x, py: y }; } else { g.second = true; } rect(x, y);
    },
    move(x, y, e, pressed) {
      const name = store.tool.name, far = g && Math.hypot(x - g.px, y - g.py) > (p.touch ? 9 : 4);
      if (name === 'select') {
        if (!g) { const h = handleAt(x, y), id = h ? [...store.sel][0] : under(x, y)[0] ?? 0; p.cursor = h ? h.cursor : id && movable(t(), id) ? 'move' : 'default'; hover(id && (h || kind(id) !== S.K_FLOOR || movable(t(), id)) ? id : 0); return; }
        if (g.type === 'press' && far) { if (g.id && movable(t(), g.id) && !e.altKey) { if (!store.sel.has(g.id)) select(g.id); const ids = [...store.sel].filter(id => HBStore.Find(t(), id) >= 0), { px, py } = g; startMove(ids.length > 1 ? ids : [g.id], px, py); } else g = { type: 'band', a: p.v.toWorld(g.px, g.py), px: g.px, py: g.py, add: e.shiftKey ? [...store.sel] : [] }; }
        if (g.type === 'handle' && (far || g.going) && g.icon !== 'flip') { g.going = true; pull(x, y, e); }
        else if (g.type === 'move') move(x, y, e);
        else if (g.type === 'band') { const b = p.v.toWorld(x, y); p.band = { x0: Math.min(g.a[0], b[0]), y0: Math.min(g.a[1], b[1]), x1: Math.max(g.a[0], b[0]), y1: Math.max(g.a[1], b[1]), crossing: x < g.px }; const ids = [...new Set([...g.add, ...within(t(), store.level, p.band, p.band.crossing, store.layers)])]; if (String(ids) !== g.was) { g.was = String(ids); select(ids); } }
        return;
      }
      p.cursor = 'crosshair';
      if (PLACES.has(name)) { if (g && name === 'stair') { const a = p.v.toWorld(g.px, g.py), b = p.v.toWorld(x, y), dir = Math.atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI, flat = Math.round(dir / 90) * 90; g.way = far ? { x: a[0], y: a[1], dir: ((Math.abs(dir - flat) < 25 ? flat : Math.round(dir / 15) * 15) + 360) % 360 } : null; } if (g?.wall && far && !g.span && Math.abs(toWall(g.wall, ...p.v.toWorld(x, y)).s - g.wall.s) > 250) g.span = g.wall; aim(x, y, e); } else if (name === 'measure') tape(x, y, e); else if (name === 'wall') wall(x, y, e); else if (DRAWS.has(name)) rect(x, y); if (g && far && pressed) g.pulled = true;
    },
    up(x, y, e) {
      const name = store.tool.name; if (!g) return;
      if (name === 'select') {
        const was = g; g = null; if (was.type === 'press') { clear(); return click(x, y, e); }
        if (was.type === 'handle' && was.icon === 'flip') { clear(); keep(M.plan(t(), (t, ops) => HBPlace.Hinge(t, ops, was.id)), 'Door swings another way'); return; }
        const what = was.type === 'move' ? was.ids.length > 1 ? `${was.ids.length} things moved` : `${NAMES[kind(was.ids[0])]} moved` : was.type === 'handle' ? was.name === 'turn' ? `${NAMES[kind(was.id)]} turned` : was.name === 'slide' ? 'Wall moved' : 'Size changed' : ''; clear();
        if (was.good) keep(was.good, what); if (was.why) say(was.why, true); if (was.type === 'move' || was.type === 'handle') last = null; return;
      }
      if (PLACES.has(name)) { place(x, y, e); g = null; p.draw(); return; }
      if (name === 'measure') { tape(x, y, e); if (g.pulled || g.second) { g = null; } else g.second = true; return; }
      if (name === 'wall') { if (!g.pulled && !g.second && !g.open) { g.open = true; return; } g.pulled = g.second = false; return wallDone(x, y, e); }
      if (!g.pulled && !g.second) return; rect(x, y); const was = g; g = null;
      if (!was.good) { const why = p.tag?.bad ? p.tag.text : HBRules.Text(HBRules.WALL_SHORT); clear(); return say(why, true); } const made = keep(was.good, { room: 'Room built', floor: 'Floor laid', hole: 'Hole cut' }[name]); clear(); if (made && was.why) say(was.why, true);
    },
    leave() { hover(0); if (!g && store.tool.name !== 'select') clear(); },
    /// Stops whatever is going on. True when there was something to stop.
    cancel() {
      const was = !!g || !!p.tape; g = null; p.tape = null; clear(); return was;
    },
    reset() { g = null; p.tape = null; p.room = null; clear(); },
    /// Turns what is about to be placed: the page's R does the same, through tool.rot.
    turn(by) { if (store.tool.name !== 'furniture') return false; const id = [...(p.show?.ids ?? [])][0], o = id ? HBStore.Find(p.show.table, id) : -1, now = store.tool.rot ?? (o >= 0 ? p.show.table[o + S.U_ROT] : 270), { name, ...rest } = store.tool; setTool(name, { ...rest, rot: ((now + by) % 360 + 360) % 360 }); return true; },
    /// Keys that belong to a gesture: a length while drawing a wall. True when it took the key.
    key(e) {
      if (g?.type !== 'wall') return false; if (/^[0-9.'"/ mc]$/.test(e.key) && !e.ctrlKey && !e.metaKey && (e.key !== ' ' || g.typed) && (!/[mc]/.test(e.key) || g.typed)) { g.typed += e.key; return true; }
      if (e.key === 'Backspace' && g.typed) { g.typed = g.typed.slice(0, -1); return true; }
      if (e.key === 'Enter') { if (g.typed) wallDone(p.mouse.x, p.mouse.y, e); else { g = null; clear(); } return true; } return false;
    },
    again(e) { if (p.mouse.inside && store.tool.name !== 'select' || g) api.move(p.mouse.x, p.mouse.y, e ?? p.mouse.e, p.mouse.down); },

    // ---------- keys and menus, on the selection ----------
    nudge(ax, ay, group) {
      const ids = [...store.sel].filter(id => movable(t(), id) || kind(id) === S.K_FLOOR); if (!ids.length) return false; let r; const id = ids[0], T = t(), o = HBStore.Find(T, id);
      if (ids.length > 1) r = M.moveAll(T, ids, ax, ay); else if (kind(id) === S.K_FURNITURE) { r = M.plan(T, M.put(id, { [S.X0]: T[o + S.X0] + ax, [S.Y0]: T[o + S.Y0] + ay, [S.U_AUTO]: 0 })); const bad = r.ok && M.clash(T, r.table, [id]); if (bad) r = { ok: false, why: HBRules.Text(bad) }; }
      else if (kind(id) === S.K_WALL && !M.alone(T, id)) { const w = graph(T, store.level).byId.get(id), d = ay * w.ux - ax * w.uy; if (Math.abs(d) < 1) return false; r = M.plan(T, M.wallBy(id, d)); }
      else if (kind(id) === S.K_OPENING) { const w = wallOf(T, HBStore.Find(T, T[o + S.O_WALL])), d = Math.sign(ax * w.ux + ay * w.uy) * Math.max(50, Math.hypot(ax, ay)), c = T[o + S.O_OFFSET] + T[o + S.O_WIDTH] / 2 + d; r = M.plan(T, (t, ops) => HBPlace.OpeningMove(t, ops, id, w.x0 + w.ux * c, w.y0 + w.uy * c)); }
      else if (kind(id) === S.K_STAIR || kind(id) === S.K_ELECTRICAL) { const k = Math.max(1, 50 / (Math.hypot(ax, ay) || 1)), bx = ax * k, by = ay * k; r = M.plan(T, (t, ops) => kind(id) === S.K_STAIR ? HBPlace.StairMove(t, ops, id, t[o + S.X0] + bx, t[o + S.Y0] + by, -1) : HBPlace.DeviceMove(t, ops, id, t[o + S.X0] + bx, t[o + S.Y0] + by, t[o + S.R_Z0])); }
      else r = M.moveAll(T, [id], ax, ay); if (r.why) say(r.why, true); return !!keep(r, 'Nudged', group);
    },
    rotate(by) {
      if (api.turn(by)) return true; const ids = [...store.sel]; if (!ids.length) return false; const T = t(), id = ids[0], o = HBStore.Find(T, id); let r;
      if (ids.length > 1) r = M.turnAll(T, ids, by); else if (kind(id) === S.K_FURNITURE) r = M.furnitureTurn(T, id, T[o + S.U_ROT] + by); else if (kind(id) === S.K_STAIR) r = M.plan(T, (t, ops) => HBPlace.StairMove(t, ops, id, t[o + S.X0], t[o + S.Y0], ((t[o + S.S_DIR] + by) % 360 + 360) % 360)); else if (kind(id) === S.K_OPENING) r = M.plan(T, (t, ops) => HBPlace.Hinge(t, ops, id)); else { say('That does not turn.', true); return false; }
      if (r.why) say(r.why, true); return !!keep(r, 'Turned');
    },
    remove() { const ids = [...store.sel]; if (!ids.length) return false; const r = M.plan(t(), (t, ops) => HBRoom.DeleteMany(t, ops, Int32Array.from(ids), ids.length)); if (r.why) say(r.why, true); return !!keep(r, ids.length > 1 ? `${ids.length} things deleted` : `${NAMES[kind(ids[0])]} deleted`); },
    copy() { const ids = [...store.sel]; if (!ids.length) return false; const r = M.copyAll(t(), ids); if (r.why) say(r.why, true); else if (!r.ok) say('Only furniture, doors and windows can be copied.', true); if (!r.ok) return false; const made = keep(r, 'Copied'); if (made) select(r.fresh); return !!made; },
  };
  return api;
}
