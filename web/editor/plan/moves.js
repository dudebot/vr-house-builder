// Every change the plan can make to a house, worked out on a copy: Core's planners first, and where the hand is more exact than they are,
// the exact place with Core's own checks. Nothing here touches the page or the open house.
import * as K from '../../kernel.js';
import { records } from '../../layout.js';
import { graph, toWall } from './graph.js';
import { closed, slabs } from './rooms.js';
import { holesOfStairs } from './draw.js';
const { HBSchema: S, HBStore, HBEdit, HBRules, HBRoom, HBPlace } = K;
const batch = () => HBEdit.NewBatch(HBEdit.MAX_OPS), spare = [batch(), batch()];

/// Runs planners one after the other, each on what the one before left. make(t, ops) returns a rule code, or { code, short } when it did what it
/// could but not all. Gives { ok, why, table, batches }: table is the house afterwards. Nothing is kept unless every one of them works.
export function plan(t, ...makes) {
  let table = t, why = ''; const batches = [];
  for (const make of makes) {
    const ops = batch(), r = make(table, ops) ?? 0, code = r.code ?? r; if (r.short) why = HBRules.Text(r.short);
    if (code === HBRules.NOTHING || (!code && !ops[0])) continue; if (code) return { ok: false, code, why: HBRules.Text(code), table: t, batches: [] };
    if (same(table, ops)) continue; const next = new Int32Array(t.length), bad = HBEdit.Try(table, ops, next, spare[0], spare[1]) || overHole(table, next, spare[0]); if (bad) return { ok: false, code: bad, why: HBRules.Text(bad), table: t, batches: [] };
    batches.push(ops.slice(0, 1 + ops[0] * HBEdit.OPSTRIDE)); table = next;
  }
  return { ok: batches.length > 0, code: 0, why, table, batches };
}
/// True when a batch would leave everything as it is.
function same(t, ops) { for (let i = 0; i < ops[0]; i++) { const p = HBEdit.OpAt(i), o = HBStore.Find(t, ops[p + 1]); if (ops[p] !== HBEdit.OP_PUT || o < 0 || !HBStore.Same(t, o, ops, p + 1)) return false; } return true; }
function overHole(t, next, ops) { for (let i = 0; i < ops[0]; i++) if (ops[HBEdit.OpAt(i)] === HBEdit.OP_PUT) { const bad = HBRoom.OverHole(t, next, ops[HBEdit.OpAt(i) + 1]); if (bad) return bad; } return 0; }
/// Changes fields (by offset) of one record.
export const put = (id, fields) => (t, ops) => { const r = HBEdit.AddCopy(ops, t, id); if (r < 0) return HBRules.NO_SUCH_ID; for (const [f, v] of Object.entries(fields)) ops[r + +f] = Math.round(v); };
const kindOf = (t, id) => t[HBStore.Find(t, id) + S.KIND], spin = a => ((Math.round(a / 15) * 15) % 360 + 360) % 360;

// ---------- furniture ----------
const FREE = new Set([S.FU_TABLE, S.FU_COFFEE_TABLE, S.FU_CHAIR, S.FU_RUG, S.FU_STOOL, S.FU_OTTOMAN, S.FU_ISLAND, S.FU_CEILING_FAN, S.FU_OFFICE_CHAIR, S.FU_CAR, S.FU_POOL_TABLE, S.FU_TREADMILL, S.FU_BENCH, S.FU_PLANT]);
/// The wall a piece may turn its back to: { w (see wallOf), rot, gap between the two, side }, or null.
export function backWall(t, level, type, x, y, d, reach) {
  if (FREE.has(type)) return null; let best = null;
  for (const w of graph(t, level).walls) { const p = toWall(w, x, y); if (p.s < 0 || p.s > w.len) continue; const gap = Math.abs(p.off) - w.half - d / 2; if (gap <= reach && (!best || gap < best.gap)) { const side = p.off < 0 ? -1 : 1; best = { w, gap, side, rot: HBPlace.Towards(-w.uy * side, w.ux * side) }; } }
  return best;
}
/// A piece to a point, exactly there when it stands free. magnet: near a wall it turns its back to it (rot is then only for the open room).
/// Otherwise Core finds the nearest place, up to 600 mm away.
export function furnitureTo(t, id, x, y, { rot, magnet = false, align } = {}) {
  const o = HBStore.Find(t, id), level = t[o + S.LEVEL], type = t[o + S.U_TYPE], w = t[o + S.U_W], d = t[o + S.U_D], h = t[o + S.U_H]; rot ??= t[o + S.U_ROT];
  const back = magnet ? backWall(t, level, type, x, y, d, 260) : null; if (back) { rot = back.rot; const off = (back.w.half + 15 + reachOf(rot, back.w, w, d)) * back.side, s = toWall(back.w, x, y).s; x = back.w.x0 + back.w.ux * s - back.w.uy * off; y = back.w.y0 + back.w.uy * s + back.w.ux * off; }
  if (align) ({ x, y } = align(x, y, rot, w, d, back?.w)); x = Math.round(x); y = Math.round(y);
  if (!HBPlace.Blocked(t, level, id, type, x, y, rot, w, d, h)) { const p = plan(t, put(id, { [S.X0]: x, [S.Y0]: y, [S.U_ROT]: rot, [S.U_AUTO]: 0 })); if (p.ok || !p.code) return p; }
  return plan(t, (t, ops) => HBPlace.FurnitureMove(t, ops, id, x, y, rot));
}
/// How far a turned box reaches towards a wall.
const reachOf = (rot, w, wide, deep) => { const f = Math.abs(-HBStore.Cos(rot) * w.uy + HBStore.Sin(rot) * w.ux), s = Math.abs(HBStore.Cos(rot) * w.ux + HBStore.Sin(rot) * w.uy); return (f * deep + s * wide) / 2; };
/// A new piece; what: { type, style, width, depth, height }. rot null: it finds its own way to look.
export function furnitureNew(t, level, what, x, y, { rot = null, open = 0, magnet = true, align } = {}) {
  const type = what.type, w = what.width || S.FurnitureSize(type, 0), d = what.depth || S.FurnitureSize(type, 1), h = what.height || S.FurnitureSize(type, 2), back = rot === null && magnet ? backWall(t, level, type, x, y, d, 700) : null, at = [x, y]; let r = rot ?? open;
  if (back) { r = back.rot; const off = (back.w.half + 15 + reachOf(r, back.w, w, d)) * back.side, s = toWall(back.w, x, y).s; x = back.w.x0 + back.w.ux * s - back.w.uy * off; y = back.w.y0 + back.w.uy * s + back.w.ux * off; }
  if (align) ({ x, y } = align(x, y, r, w, d, back?.w)); x = Math.round(x); y = Math.round(y); const add = (x, y, r) => (t, ops) => { const p = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_FURNITURE, level); ops.set([x, y, r, type, w, d, h, what.style ?? 0, 0], p + S.F); };
  if (!HBPlace.Blocked(t, level, 0, type, x, y, r, w, d, h)) { const p = plan(t, add(x, y, r)); if (p.ok) return p; }
  if (back && back.gap > 150) return furnitureNew(t, level, what, ...at, { rot, open, magnet: false, align }); // no place there: then where the hand is
  return plan(t, (t, ops) => HBPlace.FurnitureAs(t, ops, level, type, what.style ?? 0, x, y, r, w, d, h));
}
/// Pulls a side or corner of a piece ('left', 'front right') to a point; the opposite sides stay.
export function furnitureSize(t, id, name, x, y, step) {
  const o = HBStore.Find(t, id), r = t[o + S.U_ROT], fx = HBStore.Cos(r), fy = HBStore.Sin(r), makes = [];
  if (/left|right/.test(name)) makes.push((t, ops) => HBPlace.FurnitureStretch(t, ops, id, /left/.test(name) ? 0 : 1, x, y));
  if (/front/.test(name)) { const d = (x - t[o + S.X0]) * fx + (y - t[o + S.Y0]) * fy + t[o + S.U_D] / 2; makes.push((t, ops) => { const code = HBPlace.FurnitureSize(t, ops, id, 0, Math.max(1, Math.round(d / step) * step), 0); if (code || !ops[0]) return code; const p = 2; return HBPlace.Blocked(t, t[o + S.LEVEL], id, ops[p + S.U_TYPE], ops[p + S.X0], ops[p + S.Y0], ops[p + S.U_ROT], ops[p + S.U_W], ops[p + S.U_D], ops[p + S.U_H]) ? HBRules.NO_ROOM : 0; }); }
  return plan(t, ...makes);
}
export function furnitureTurn(t, id, rot) { const o = HBStore.Find(t, id); rot = spin(rot); return furnitureTo(t, id, t[o + S.X0], t[o + S.Y0], { rot }); }

// ---------- walls ----------
/// Moves a wall sideways, as far as the house lets it.
export const wallBy = (id, dist) => (t, ops) => { const got = new Int32Array(1), code = HBRoom.MoveWallFar(t, ops, id, Math.round(dist), 1, got); return got[0] ? { code: 0, short: code } : code; };
/// True for a wall that touches no other: it goes wherever it is dragged.
export function alone(t, id) { const g = graph(t, t[HBStore.Find(t, id) + S.LEVEL]), mine = g.edges.filter(e => e.w.id === id); return mine.length === 1 && mine[0].a.from.out.length === 1 && mine[0].b.from.out.length === 1; }
export const wallTo = (id, x0, y0, x1, y1) => (t, ops) => { put(id, { [S.X0]: x0, [S.Y0]: y0, [S.X1]: x1, [S.Y1]: y1 })(t, ops); };
/// An end of a wall to a point. A free end goes anywhere; a corner takes the walls that meet there along, so rooms stay closed; an end on the side
/// of another wall slides along its own wall.
export function wallEnd(t, id, e, x, y) {
  const o = HBStore.Find(t, id), g = graph(t, t[o + S.LEVEL]), w = g.byId.get(id), edge = g.edges.filter(q => q.w.id === id).at(e ? -1 : 0), n = (e ? edge.b : edge.a).from, others = n.out.filter(h => h.e.w.id !== id), fx = e ? w.x0 : w.x1, fy = e ? w.y0 : w.y1;
  if (!others.length) {
    if (Math.hypot(x - fx, y - fy) < 100) return { ok: false, why: HBRules.Text(HBRules.WALL_SHORT), table: t, batches: [] };
    const off = Math.abs((x - fx) * w.uy - (y - fy) * w.ux); if (off < 2) return plan(t, (t, ops) => HBRoom.MoveWallEnd(t, ops, id, e, x, y));
    if (g.edges.filter(q => q.w.id === id).length === 1) { const p = plan(t, wallTo(id, e ? w.x0 : x, e ? w.y0 : y, e ? x : w.x1, e ? y : w.y1)); if (!p.ok) return p; const at = HBStore.Find(p.table, id); for (const q of g.walls) if (q.id !== id && HBRules.Crosses(p.table, at, HBStore.Find(p.table, q.id))) return { ok: false, why: HBRules.Text(HBRules.IN_THE_WAY), table: t, batches: [] }; return p; }
    return plan(t, (t, ops) => HBRoom.MoveWallEnd(t, ops, id, e, x, y));
  }
  if (!others.some(h => h.e.w.x0 === (e ? w.x1 : w.x0) && h.e.w.y0 === (e ? w.y1 : w.y0)) && !others.some(h => h.e.w.x1 === (e ? w.x1 : w.x0) && h.e.w.y1 === (e ? w.y1 : w.y0))) return plan(t, (t, ops) => HBRoom.MoveWallEnd(t, ops, id, e, x, y));
  // a corner: each of the two directions there moves sideways until the corner is at the point
  const mate = others.find(h => Math.abs(h.ux * w.uy - h.uy * w.ux) > 0.2)?.e.w, dx = x - n.x, dy = y - n.y, makes = []; for (const q of mate ? [w, mate] : [w]) { const d = dy * q.ux - dx * q.uy; if (Math.abs(d) >= 1) makes.push(wallBy(q.id, d)); }
  let table = t, why = ''; const batches = []; for (const m of makes) { const p = plan(table, m); if (p.ok) { table = p.table; batches.push(...p.batches); } why = p.why || why; } return { ok: batches.length > 0, why, table, batches };
}
/// A wall (role: 0 inner, 1 outer, -1 by itself), and floor in the room it closes when there is none yet.
export function wallNew(t, level, x0, y0, x1, y1, role = -1) {
  const before = closed(t, level).length; return plan(t, (t, ops) => HBRoom.Wall(t, ops, level, x0, y0, x1, y1, role), (t, ops) => { const now = closed(t, level); if (now.length <= before) return; for (const r of now) if (!HBRoom.FloorAt(t, level, r.x, r.y)) floorIn(ops, level, r); });
}
export function floorIn(ops, level, room) { for (const f of slabs(room.line)) { const p = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_FLOOR, level); if (p >= 0) ops.set([f.x0, f.y0, f.x1, f.y1, f.type, f.skewLeft, f.skewRight], p + S.F); } }

// ---------- several things at once ----------
/// Moves everything in ids by the same way, or nothing.
export function moveAll(t, ids, dx, dy) {
  dx = Math.round(dx); dy = Math.round(dy); const has = new Set(ids), level = t[HBStore.Find(t, ids[0]) + S.LEVEL], g = graph(t, level), walls = ids.filter(id => kindOf(t, id) === S.K_WALL), was = new Map(ids.map(id => { const o = HBStore.Find(t, id); return [id, [t[o + S.X0], t[o + S.Y0]]]; }));
  // walls whose neighbours all come along are simply put elsewhere; others are pulled, and the house stretches
  const loose = walls.every(id => g.edges.filter(e => e.w.id === id).every(e => [e.a, e.b].every(h => h.from.out.every(q => has.has(q.e.w.id))))), makes = [], stairs = ids.filter(id => kindOf(t, id) === S.K_STAIR), holes = holesOfStairs(t, level);
  if (!loose) { const done = new Set(); for (const id of walls) { const w = g.byId.get(id), d = dy * w.ux - dx * w.uy, line = `${Math.round(w.ux * 1000)} ${Math.round(w.uy * 1000)} ${Math.round(w.y0 * w.ux - w.x0 * w.uy)}`; if (Math.abs(d) < 1 || done.has(line)) continue; done.add(line); makes.push((t, ops) => HBRoom.MoveWall(t, ops, id, Math.round(d))); } }
  makes.push((t, ops) => {
    for (const id of ids) {
      const o = HBStore.Find(t, id), kind = t[o + S.KIND]; if (o < 0 || kind === S.K_STAIR || kind === S.K_OPENING || (kind === S.K_WALL && !loose) || (kind === S.K_FLOOR && holes.has(id))) continue;
      const [x, y] = was.get(id), mx = x + dx - t[o + S.X0], my = y + dy - t[o + S.Y0]; if (!mx && !my) continue; const r = HBEdit.AddCopy(ops, t, id); if (r < 0) return HBRules.TOO_MUCH; ops[r + S.X0] += mx; ops[r + S.Y0] += my;
      if (kind === S.K_WALL || kind === S.K_FLOOR) { ops[r + S.X1] += mx; ops[r + S.Y1] += my; } else if (kind === S.K_ELECTRICAL || kind === S.K_PLUMBING) { ops[r + S.R_X1] += mx; ops[r + S.R_Y1] += my; ops[r + S.R_AUTO] = 0; }
    }
  });
  for (const id of stairs) makes.push((t, ops) => { const [x, y] = was.get(id); const code = HBPlace.StairMove(t, ops, id, x + dx, y + dy, -1); return code; });
  const p = plan(t, ...makes); if (!p.ok) return p; const bad = clash(t, p.table, ids); if (bad) return { ok: false, why: HBRules.Text(bad), table: t, batches: [] };
  return p;
}
/// What Core's planners would have refused: furniture in something that it was not in before, or walls newly across each other.
export function clash(t, next, ids) {
  for (const id of ids) {
    const o = HBStore.Find(next, id), was = HBStore.Find(t, id); if (o < 0) continue;
    if (next[o + S.KIND] === S.K_FURNITURE && blocked(next, o) && !(was >= 0 && blocked(t, was))) return HBRules.NO_ROOM;
    if (next[o + S.KIND] === S.K_WALL) { for (const q of records(next, S.K_WALL, next[o + S.LEVEL])) if (q !== o && HBRules.Crosses(next, o, q) && !(was >= 0 && HBStore.Find(t, next[q]) >= 0 && HBRules.Crosses(t, was, HBStore.Find(t, next[q])))) return HBRules.IN_THE_WAY; }
  }
  return 0;
}
const blocked = (t, o) => HBPlace.Blocked(t, t[o + S.LEVEL], t[o], t[o + S.U_TYPE], t[o + S.X0], t[o + S.Y0], t[o + S.U_ROT], t[o + S.U_W], t[o + S.U_D], t[o + S.U_H]);

/// Turns pieces of furniture together about their middle.
export function turnAll(t, ids, by) {
  const all = ids.filter(id => kindOf(t, id) === S.K_FURNITURE).map(id => HBStore.Find(t, id)); if (!all.length) return { ok: false, why: '', table: t, batches: [] }; const xs = all.map(o => t[o + S.X0]), ys = all.map(o => t[o + S.Y0]), cx = (Math.min(...xs) + Math.max(...xs)) / 2, cy = (Math.min(...ys) + Math.max(...ys)) / 2, a = spin(by), c = HBStore.Cos(a), s = HBStore.Sin(a);
  const p = plan(t, (t, ops) => { for (const o of all) put(t[o], { [S.X0]: cx + (t[o + S.X0] - cx) * c - (t[o + S.Y0] - cy) * s, [S.Y0]: cy + (t[o + S.X0] - cx) * s + (t[o + S.Y0] - cy) * c, [S.U_ROT]: spin(t[o + S.U_ROT] + a), [S.U_AUTO]: 0 })(t, ops); }), bad = p.ok && clash(t, p.table, ids); return bad ? { ok: false, why: HBRules.Text(bad), table: t, batches: [] } : p;
}
/// Copies furniture beside itself and doors and windows along their wall. The ids of the copies are p.fresh.
export function copyAll(t, ids) {
  const first = t[S.NEXT_ID], makes = []; let left = 0;
  for (const id of ids) {
    const o = HBStore.Find(t, id), kind = t[o + S.KIND], level = t[o + S.LEVEL];
    if (kind === S.K_FURNITURE) makes.push((t, ops) => {
      const o = HBStore.Find(t, id), r = t[o + S.U_ROT], w = t[o + S.U_W], d = t[o + S.U_D], h = t[o + S.U_H], type = t[o + S.U_TYPE]; let at = null;
      for (const [u, n] of [[0, 1], [0, -1], [1, 0], [-1, 0]]) { const x = Math.round(t[o + S.X0] + HBStore.Cos(r) * u * (d + 1) - HBStore.Sin(r) * n * (w + 1)), y = Math.round(t[o + S.Y0] + HBStore.Sin(r) * u * (d + 1) + HBStore.Cos(r) * n * (w + 1)); if (!HBPlace.Blocked(t, level, 0, type, x, y, r, w, d, h)) { at = [x, y]; break; } }
      if (!at) return HBRules.NO_ROOM; const p = HBEdit.AddCopy(ops, t, id); ops[p] = 0; ops[p + S.X0] = at[0]; ops[p + S.Y0] = at[1]; ops[p + S.U_AUTO] = 0;
    });
    else if (kind === S.K_OPENING) makes.push((t, ops) => {
      const o = HBStore.Find(t, id), w = HBStore.Find(t, t[o + S.O_WALL]), wide = t[o + S.O_WIDTH], at = HBPlace.Fit(t, w, 0, t[o + S.O_OFFSET] + wide * 1.5 + 100, wide, 6000); if (at < 0) return HBRules.OPENING_OUTSIDE; const p = HBEdit.AddCopy(ops, t, id); ops[p] = 0; ops[p + S.O_OFFSET] = at;
    });
    else left++;
  }
  const p = plan(t, ...makes); p.fresh = []; if (p.ok) for (let i = first; i < p.table[S.NEXT_ID]; i++) if (HBStore.Find(p.table, i) >= 0) p.fresh.push(i); p.left = left; return p;
}
