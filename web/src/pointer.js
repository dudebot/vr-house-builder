// One house and one pointer: the states of docs/UX.md section 4, what a press, a drag and a release do, and undo.
// The page (app.js) feeds it events and draws the bar; the numbers in brackets are sections of UX.md.
import * as K from '../kernel.js';
import { readLayout, writeLayout, records, CAPACITY } from '../layout.js';
import * as V from './scene.js';
import * as Q from './tools.js';
import * as Chi from './flow.js';
import * as Menu from './menu.js';
const { HBSchema: S, HBStore, HBEdit, HBRules: R, HBGeom: G, HBMenu: M, HBPack } = K, S3 = V.S3;
export const AWAY = 0, IDLE = 1, HOVER = 2, PRESSED = 3, DRAGGING = 4, PINNED = 5;

export const H = { // everything the page needs to see
  table: null, name: '', level: 0, tool: M.T_CHANGE, kinds: Array(M.TOOLS).fill(0), state: IDLE, over: null, plan: null, moved: false, mouse: [innerWidth / 2, innerHeight / 2],
  undo: [], redo: [], former: null, routed: 0, stale: 0, lifted: false, insideUntil: 0, inside: false, studs: false, found: [], looked: -1, did: {}, outside: false, menu: null, untouched: false, turned: 0, size: null,
  message: '', said: 0, messageBad: false, messageUntil: 0, onChange: () => { }, onTag: () => { }, onHouse: () => { },
};
let grab = null, now = null, startAt = null, swallow = false, quietTap = false, many = [], lastDir = 0, deafUntil = 0;
export const GRABS = ['wall', 'end', 'slide', 'edge', 'piece', 'size', 'stair', 'device'];
export const kind = () => H.kinds[H.tool], elev = () => G.Elevation(H.table, H.level), inStroke = () => H.state >= PRESSED;
export const levels = () => { const t = H.table; return records(t, S.K_LEVEL).sort((a, b) => t[a + S.LV_ELEV] - t[b + S.LV_ELEV]).map(o => t[o]); };
export function say(s, bad) { H.message = s; H.messageBad = !!bad; H.messageAt = here(); H.messageUntil = performance.now() + 4000; H.said++; H.onTag(); }

// ---------- the pointer [2] ----------
export const locked = () => document.pointerLockElement === V.el, spot = () => S3.view === 'walk' && locked() ? [innerWidth / 2, innerHeight / 2] : H.mouse;
export const beam = () => { if (S3.view === 'walk') V.placeEye(elev() + 1600 + (H.lifted ? 6000 : 0)); V.aim(...spot()); };
const look = () => { beam(); return { list: V.hits(H.table, H.level), floor: V.onPlane(elev()) }; };
const target = () => Q.target(H.table, H.level, H.tool, kind(), look());
/// Where the beam is on the surface this stroke runs on, or the last good point.
function onStroke(g) {
  let q; beam(); if (g.carry && g.do !== 'slide') q = looked(g); else
  if (['draw', 'place', 'steps', 'set'].includes(g.do)) q = V.onPlane(elev());
  else if (['open', 'slide', 'edge'].includes(g.do)) {
    const f = Q.wallFrame(H.table, g.wall); q = g.top || S3.view === 'top' ? V.onPlane(elev() + g.z) : V.onUpright(g.x, g.y, f.nx, f.ny);
    if (g.do === 'slide') { const h = V.hits(H.table, H.level).find(h => h.kind === S.K_WALL), s = q ? (q.x - f.x) * f.ux + (q.y - f.y) * f.uy : -1e9; if (h && h.id !== g.wall && (s < -300 || s > f.len + 300 || (S3.view !== 'walk' && Math.hypot(h.x - q.x, h.y - q.y) > 900))) q = { x: h.x, y: h.y, wall: h.id }; }
  } else q = S3.view === 'top' || !g.foot ? V.onPlane(elev() + g.z) : V.onFoot(g.foot);
  return q ?? now ?? g;
}
/// A carried thing goes where the player looks, as new furniture does: to the foot of a wall or onto the floor.
function looked(g) { const l = look(), h = l.list.find(h => h.kind !== S.K_FLOOR && h.kind !== S.K_PLUMBING), hit = h && !(l.floor && l.floor.dist < h.dist - 0.02) ? h : l.floor; return hit?.id === g.id ? { x: g.x, y: g.y } : hit; }
/// How far the aim has left a place, over the dead zone of a tap or not: 1.5 degrees walking, 6 pixels otherwise.
function left(from) { const s = spot(), w = V.walker, deg = S3.view === 'walk' ? S3.camera.fov / innerHeight : 0, off = Math.hypot(s[0] - from.at[0], s[1] - from.at[1]); return deg ? Math.hypot(w.yaw - from.yaw, w.pitch - from.pitch) * 57.3 + off * deg > 1.5 : off > 6; }
const here = () => ({ at: spot().slice(), yaw: V.walker.yaw, pitch: V.walker.pitch });
const planned = (g, q, moved) => Q.plan(H.table, H.level, H.tool, kind(), g, q, moved, { turn: H.turned, dir: lastDir, size: H.size });
const box = (a, b, c, d) => { const z = elev() + 40; return [[a, b, c, b, z], [c, b, c, d, z], [c, d, a, d, z], [a, d, a, b, z]].map(line => ({ line })); };
const dot = p => [{ point: [p.x, p.y, elev() + 40], snap: p.snap }];
export function refresh() {
  if (!H.table) return; if (H.state === AWAY) { H.over = H.plan = null; V.mark(null); V.ghost(null); return H.onTag(); }
  // a refusal belongs to the place it was given: with the aim elsewhere it would argue with a good ghost
  if (H.messageBad && H.message && left(H.messageAt)) H.message = '';
  if (H.menu) return Menu.refresh();
  if (!inStroke()) {
    if (H.outside) { H.over = H.plan = null; H.state = IDLE; V.ghost(null); V.mark(H.table, chiMarks()); return H.onTag(); }
    const o = H.over = target(), m = chiMarks(); if (o.del && (o.del !== o.id || !o.do)) m.push({ id: o.del, look: 'thin' }); // what X would take is always outlined
    H.state = o.do ? HOVER : IDLE; H.plan = null;
    // just built here and the aim still rests: say so, instead of a red "no room" for a second one on the same spot
    if (H.rest && !left(H.rest)) { o.text = H.rest.text; o.no = undefined; V.ghost(null); V.mark(H.table, m); return H.onTag(); } H.rest = null;
    if (['open', 'place', 'steps', 'set'].includes(o.do)) preview(H.plan = planned(o, o, false));
    else { V.ghost(null); if (o.do === 'draw') m.push(...dot(o)); else if (o.id || o.spot) m.push({ id: o.id ?? o.spot, look: o.do === 'delete' ? 'bad' : 'hover', arrow: o.arrow, x: o.x, y: o.y, z: o.z }); }
    V.mark(H.table, m); return H.onTag();
  }
  if (grab.do === 'delete') {
    if (H.moved && Q.kindOf(H.table, grab.id) !== S.K_WALL) { const t = target(); if (t.do === 'delete' && !many.includes(t.id) && sort(t.id) === sort(grab.id)) many.push(t.id); }
    H.plan = { text: Q.deleteText(H.table, many) }; V.ghost(null); V.mark(H.table, many.map(id => ({ id, look: 'bad' }))); return H.onTag();
  }
  if (grab.quiet && !H.moved) { H.plan = { text: '' }; V.ghost(null); V.mark(H.table, []); return H.onTag(); } // closed a menu; nothing yet
  now = onStroke(grab); const p = H.plan = planned(grab, now, H.moved || H.state === PINNED); preview(p);
  V.mark(H.table, grab.do === 'draw' ? [...dot(grab), ...(p.point ? dot({ x: p.point[0], y: p.point[1], snap: p.snap }) : []), ...(p.box ? box(...p.box) : [])] : grab.id ? [{ id: grab.id, arrow: H.moved || grab.carry ? null : grab.arrow, x: grab.x, y: grab.y, z: grab.z }] : []); H.onTag();
}
/// Feng shui: a small mark over each thing a rule is about; the outline and the line only for the finding being looked at.
function chiMarks() {
  if (!Chi.state.on) return []; const f = H.found[H.looked >= 0 ? H.looked : H.found.findIndex(f => H.over?.id && f.ids[0] === H.over.id)], seen = new Set(), out = [];
  for (const g of H.found) if (g.ids.length && !seen.has(g.ids[0])) { seen.add(g.ids[0]); out.push({ flag: g.ids[0], sev: g.sev }); }
  if (f) out.push(...f.ids.map(id => ({ id, look: 'sev' + f.sev })), ...(f.line ? [{ line: f.line, rush: true }] : [])); return out;
}
/// What counts as "the same type" for a delete stroke.
function sort(id) { const t = H.table, o = HBStore.Find(t, id), k = t[o + 1], f = { [S.K_OPENING]: S.O_TYPE, [S.K_FURNITURE]: S.U_TYPE, [S.K_ELECTRICAL]: S.R_TYPE, [S.K_PLUMBING]: S.R_TYPE, [S.K_FLOOR]: S.FL_TYPE }[k]; let v = f ? t[o + f] : 0; if (k === S.K_OPENING && v < S.OP_WINDOW) v = 0; return k * 100 + v; }
/// The same trial run the referee does; the ghost is its result.
export function preview(p) {
  if (!p.ops?.[0]) { p.bad ||= !!p.code && p.code !== R.NOTHING; if (p.code === R.NOTHING && p.already) { p.bad = true; p.why = p.already; } if (p.bad) p.why ||= R.Text(p.code); V.ghost(null); return; }
  const r = Q.trial(H.table, p.ops); p.code ||= r.code; p.bad = p.code !== R.OK; if (p.bad) p.why ||= R.Text(p.code); if (!r.code) return V.ghost(r.table, r.ids, p.bad ? 'bad' : 'good');
  const s = H.table.slice(), ids = []; for (let i = 0; i < p.ops[0]; i++) { const o = HBEdit.OpAt(i); if (p.ops[o] === HBEdit.OP_PUT) { const c = p.ops.slice(o + 1, o + 1 + S.STRIDE); if (c[0] <= 0) c[0] = 64000 + i; HBStore.Put(s, c, 0); ids.push(c[0]); } } V.ghost(s, ids, 'bad');
}

// ---------- strokes [4] ----------
const begin = () => { grab.foot ??= S3.view === 'walk' && V.slope() > -0.342 ? V.footOf(grab.x, grab.y, elev()) : null; startAt = here(); H.state = PRESSED; };
/// Beside the tiles of an open menu a press closes it, and only a drag does more.
export function press() {
  if (H.state === AWAY) return; if (performance.now() < deafUntil) { swallow = true; quietTap = false; return; } let quiet = false; if (H.menu) { if (Menu.press()) return; quiet = true; } H.message = ''; H.rest = null;
  if (H.state === PINNED && grab.carry) { begin(); H.moved = grab.second = true; return refresh(); }
  if (H.state === PINNED) { const near = nearPin(); begin(); H.moved = grab.second = !near; return refresh(); } // at the pinned corner a drag starts over from it, and a tap leaves it [DECISIONS 19]
  refresh(); startAt = here(); const o = H.over; if (!o.do) { swallow = true; quietTap = quiet; return quiet ? undefined : say(o.no); } if (o.do === 'house') { swallow = true; return H.onHouse(kind()); }
  grab = o; grab.quiet = quiet; now = null; H.moved = false; many = o.do === 'delete' ? [o.id] : []; begin(); refresh();
}
/// Just built here: a tick instead of a ghost for a second one, until the aim moves on.
export function rest(text) { H.rest = { ...here(), text: text + ' ✓' }; }
/// Within 0.6 m of the pinned corner, or 3 degrees of the beam to it.
function nearPin() { const p = look().floor; if (p && Math.hypot(p.x - grab.x, p.y - grab.y) < 600) return true; const s = V.screen(H.table, H.level, grab.x, grab.y), a = spot(); return s[2] < 1 && Math.hypot(s[0] - a[0], s[1] - a[1]) < (S3.view === 'top' ? 14 : 3 / S3.camera.fov * innerHeight * (S3.view === 'walk' ? 1 : 0.4)); }
export function motion() {
  if (H.state === PRESSED && !H.moved) H.moved = left(startAt);
  if (H.state === PRESSED && H.moved) H.state = DRAGGING; refresh();
}
export function release() {
  if (H.menu) return Menu.release(); if (swallow) { swallow = false; if (quietTap && !left(startAt)) Menu.tapped(); quietTap = false; return refresh(); } if (H.state !== PRESSED && H.state !== DRAGGING) return; const g = grab, p = H.plan, dragged = H.moved;
  if (g.quiet && !dragged) { end(); Menu.tapped(); return refresh(); }
  if (g.do === 'delete') { const ids = many; end(); remove(ids); return refresh(); }
  if (g.do === 'draw' && !g.second && !H.moved && g.corner) { end(); return Menu.open(g.corner); } // a corner of what stands there
  if (g.do === 'draw' && !g.second && !H.moved) { H.state = PINNED; return refresh(); }
  if (g.carry && p.bad) { H.state = PINNED; H.moved = false; say(p.why, true); return refresh(); } // still in hand: the next press may find a better place
  end(); if (p.tap) return Menu.open(g); if (p.bad) { say(p.why + (['open', 'place'].includes(g.do) && g.wall && dragged ? ' To move the wall, choose Change.' : ''), true); return refresh(); }
  if (g.carry && !p.ops?.[0]) { say('Left where it was.'); return refresh(); } const done = p.text.replace(/^New (.)/, (_, c) => c.toUpperCase());
  if (p.ops?.[0]) { if (['place', 'piece'].includes(g.do)) lastDir = p.ops[HBEdit.OpAt(0) + 1 + S.U_ROT]; H.turned = 0; if (!commit(p.ops, done)) { H.did[H.tool] = (H.did[H.tool] ?? 0) + 1; if (['open', 'place', 'steps', 'set', 'draw'].includes(g.do)) rest(done); if (p.why && p.why !== 'Joins the other wall.') say(p.why); } } else if (p.why || g.do === 'set') say(p.why || 'Nothing is missing here.', true);
  refresh();
}
export function end() { const back = grab?.back; deafUntil = 0; H.state = IDLE; grab = now = H.plan = null; H.moved = false; many = []; if (back !== undefined && back !== H.tool) { H.tool = back; H.onChange(); } }
/// Begun in the menu, ended by the next press: what is held, and whether the tool is only lent for it.
export const waiting = () => H.state !== PINNED && !grab?.second ? '' : grab.carry ? 'Click to put it down. Right button: leave it.' : grab.only === 'wall' ? 'Click its other end.' : grab.only === 'room' ? 'Click the other corner.' : 'Click the other corner, or drag.', lent = () => grab?.back !== undefined;
function wait(g) { grab = g; now = null; H.moved = false; H.rest = null; H.message = ''; H.state = PINNED; deafUntil = performance.now() + 350; refresh(); } // the second half of a double click on the tile must not end it
export const carry = id => wait(Q.carried(H.table, id));
/// The first corner of a room or wall at the tapped spot, as if it had been pinned with Build. only: 'wall', 'room' or both.
export function drawFrom(x, y, only) { const back = H.tool, c = Q.cornerAt(H.table, H.level, x, y); H.tool = M.T_BUILD; H.kinds[M.T_BUILD] = M.B_ROOM; H.onChange(); wait({ do: 'draw', x: c.x, y: c.y, z: 0, snap: c.snap, text: 'First corner', only, back }); }
export const deafen = () => { deafUntil = performance.now() + 350; };
export function cancel() { if (!inStroke()) return false; H.message = ''; if (H.state !== PINNED) swallow = true; end(); refresh(); return true; }
export const forget = () => { swallow = false; };

// ---------- edits [8] ----------
export function commit(ops, text, group = 0) {
  const back = HBEdit.NewBatch(ops[0]), code = HBEdit.Apply(H.table, ops, back); if (code) { say(R.Text(code), true); return code; }
  H.untouched = false; H.undo.push({ ops: ops.slice(0, 1 + ops[0] * HBEdit.OPSTRIDE), back, text, group }); H.redo = []; if (!group) H.stale = H.routed; changed(); return 0;
}
function step(from, to, word) {
  if (Menu.close()) return refresh(); if (inStroke()) return cancel(); if (!from.length) return say(`Nothing to ${word}.`); let e, n = 0;
  do { e = from.pop(); const ops = e.back.slice(), back = HBEdit.NewBatch(ops[0]), code = HBEdit.Untouched(H.table, e.ops) ? HBEdit.Apply(H.table, ops, back) : R.STALE; if (code) { say(`Can't ${word}: it changed since.`, true); break; } to.push({ ...e, ops, back }); n++; } while (e.group && from.at(-1)?.group === e.group);
  changed(); if (n) say(`${word === 'undo' ? 'Undone' : 'Done again'}: ${e.text[0].toLowerCase()}${e.text.slice(1)}.`);
}
export const undo = () => step(H.undo, H.redo, 'undo'), redo = () => step(H.redo, H.undo, 'redo');
export function remove(ids) { const text = Q.deleteText(H.table, ids).slice(7), p = Q.remove(H.table, ids); if (p.code) return say(R.Text(p.code), true); if (!commit(p.ops, text + ' deleted')) { H.did[M.T_DELETE] = (H.did[M.T_DELETE] ?? 0) + 1; say(`Deleted: ${text}. U brings it back.`); } }
export function deleteKey() { if (Menu.key(M.TAP_DELETE)) return; if (H.state === PINNED) { const held = grab.carry && grab.id; end(); if (held) { remove([held]); return refresh(); } refresh(); } if (inStroke()) return; if (H.tool === M.T_HOUSE) return say('X does nothing with House. Choose another tool.'); const id = H.over?.del; H.rest = null; if (id && HBStore.Find(H.table, id) >= 0) remove([id]); else say('Nothing here to delete.'); }
export function turnKey() {
  if (Menu.key(M.TAP_TURN)) return; const o = H.over; if (grab?.carry) return say('Put it down first.'); if (inStroke()) return; if (o?.id && ['piece', 'size', 'slide', 'edge', 'stair'].includes(o.was ?? o.do)) { const r = Q.turn(H.table, o.id), n = Q.nameOf(H.table, o.id); if (r.code) return say(R.Text(r.code), true); return void commit(r.ops, n + ' turned'); }
  if (!['place', 'steps'].includes(o?.do)) return say('Nothing here to turn.'); if (o.do === 'steps' && !H.turned && H.plan?.ops[0]) lastDir = H.plan.ops[HBEdit.OpAt(0) + 1 + S.S_DIR]; H.turned += H.table[S.GRID_KIND] ? 30 : 90; if (o.do === 'place') H.turned %= 360; refresh();
}
export const rebuild = () => V.build(H.table, H.level, { studs: H.studs, inside: H.inside || performance.now() < H.insideUntil, all: H.state === AWAY });
export function changed() { Menu.close(); const l = levels(); if (!l.includes(H.level)) H.level = l.at(-1) ?? 0; rebuild(); Chi.start(H.table, H.level); H.found = []; H.looked = -1; H.onChange(); refresh(); }
/// A sample travels as the short code the world uses, not as JSON.
function unpack(s) { const table = HBStore.Create(CAPACITY, 0, 100); if (HBPack.Unpack(HBPack.FromText(s.code), table) !== HBPack.OK) throw new Error('damaged sample'); return { table, name: s.name }; }
export function load(json, title) { const r = json.code ? unpack(json) : readLayout(json); if (H.table) H.former = writeLayout(H.table, H.name); H.table = r.table; H.name = r.name || title || ''; H.undo = []; H.redo = []; H.stale = H.routed = H.insideUntil = 0; H.untouched = false; if (H.state !== AWAY) end(); H.tool = records(H.table, S.K_WALL).length ? M.T_CHANGE : M.T_BUILD; /* what is there is changed, an empty plot is built on */ H.level = levels()[0] ?? 0; V.lookAt(H.table, H.level); changed(); }
export function goLevel(id) { const z = elev(); H.level = id; V.raise(elev() - z); changed(); }
