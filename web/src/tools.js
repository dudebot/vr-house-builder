// What a press takes hold of and what a drag makes of it: sections 5 and 6 of docs/UX.md, on top of the kernel's planners.
// Nothing here draws or listens, so the same functions run in Node.
import * as K from '../kernel.js';
import { records } from '../layout.js';
const { HBSchema: S, HBStore, HBRules: R, HBEdit, HBGeom: G, HBTools: T, HBRoom: Room, HBPlace: Place, HBMenu: M, HBSets: Sets } = K;

export const OPS = HBEdit.MAX_OPS, batch = (n = OPS) => HBEdit.NewBatch(n);
export const SNAP = 500, STEP = 100, REACH = 300;
const m1 = mm => (mm / 1000).toFixed(1);
const STRETCH = { has: type => Place.Stretches(type) };
const rec = (t, id) => HBStore.Find(t, id);
export const kindOf = (t, id) => { const o = rec(t, id); return o < 0 ? 0 : t[o + 1]; };
export function nameOf(t, id) {
  const o = rec(t, id); if (o < 0) return 'it'; const k = t[o + 1];
  if (k === S.K_WALL) return 'wall'; if (k === S.K_STAIR) return 'stairs'; if (k === S.K_FURNITURE) return M.PieceName(t[o + S.U_TYPE]).toLowerCase();
  if (k === S.K_OPENING) return ['door', 'front door', 'back door', 'window', 'doorway'][t[o + S.O_TYPE]];
  if (k === S.K_FLOOR) return t[o + S.FL_TYPE] === S.FLOOR_VOID ? 'hole' : 'floor';
  if (k === S.K_ELECTRICAL) return ['cable', 'outlet', 'switch', 'light', 'panel'][t[o + S.R_TYPE]]; return 'pipe';
}
const step = grid => grid[S.GRID_KIND] ? 0 : SNAP;

/// Along a wall: distance from its start of the nearest point to (x, y), and how far off.
export function along(t, wall, x, y) { const s = new Float64Array(1), d = R.WallDistance(t, rec(t, wall), x, y, s); return [s[0], d]; }
export function wallFrame(t, id) { const o = rec(t, id), l = HBStore.WallLength(t, o), ux = (t[o + 5] - t[o + 3]) / l, uy = (t[o + 6] - t[o + 4]) / l; return { x: t[o + 3], y: t[o + 4], ux, uy, nx: -uy, ny: ux, len: l, thick: t[o + S.W_THICK] }; }
/// 0 or 1 for a wall end nothing else touches within 400 of (x, y), else -1
function freeEnd(t, level, id, x, y) {
  const o = rec(t, id), s = new Float64Array(1);
  for (const e of [0, 1]) { const px = t[o + 3 + 2 * e], py = t[o + 4 + 2 * e]; if (Math.hypot(px - x, py - y) > 400) continue; if (!records(t, S.K_WALL, level).some(w => w !== o && R.WallDistance(t, w, px, py, s) < 2)) return e; }
  return -1;
}
/// Within 300 of a joint with another wall, but never more than a quarter of the wall: rooms mostly start in a corner.
function nearJoint(t, level, h) {
  const o = rec(t, h.id), s = new Float64Array(1), reach = Math.min(300, HBStore.WallLength(t, o) / 4) + t[o + S.W_THICK] / 2;
  return records(t, S.K_WALL, level).some(w => w !== o && [[o, w], [w, o]].some(([a, b]) => [3, 5].some(e => R.WallDistance(t, b, t[a + e], t[a + e + 1], s) < 2 && Math.hypot(t[a + e] - h.x, t[a + e + 1] - h.y) < reach)));
}
/// An empty doorway (kind opening) or hole under the plan point. In Change and Build only within 250 of a doorway's sides.
function emptyAt(t, level, p, tool) {
  if (!p) return 0; const id = T.EmptyAt(t, level, p.x, p.y); if (!id) return 0; if (kindOf(t, id) === S.K_FLOOR) return tool === M.T_DELETE || tool === M.T_CHANGE ? id : 0;
  if (tool !== M.T_BUILD && tool !== M.T_CHANGE) return id; const o = rec(t, id), [s] = along(t, t[o + 3], p.x, p.y); return Math.min(s - t[o + 4], t[o + 4] + t[o + 5] - s) < 250 ? id : 0;
}

/// p: { hit, floor, list } from the pointer. Returns what a press would do: { do, id, x, y, z, text, no }.
export function target(t, level, tool, kind, p) { const g = aimed(t, level, tool, kind, p); g.del = doomed(t, level, tool, p); return g; }
/// What the X key would delete here: the nearest thing, whatever tool is chosen. Floors and holes only with Build and Delete, nothing with House.
function doomed(t, level, tool, p) {
  if (tool === M.T_HOUSE) return 0; const near = p.list.find(h => h.kind !== S.K_FLOOR), solid = near && !(p.floor && p.floor.dist < near.dist - 0.02) ? near : null; if (solid && solid.kind !== S.K_WALL) return solid.id;
  const e = p.floor && (!solid || p.floor.dist < solid.dist + 0.3) ? T.EmptyAt(t, level, p.floor.x, p.floor.y) : 0, floors = tool === M.T_BUILD || tool === M.T_DELETE;
  if (e && (kindOf(t, e) === S.K_OPENING || (floors && !solid))) return e; return solid?.id || (floors ? bareFloor(t, level, p) : 0);
}
function aimed(t, level, tool, kind, p) {
  const flat = h => h.kind === S.K_FURNITURE && t[rec(t, h.id) + S.U_TYPE] === S.FU_RUG, draws = tool === M.T_BUILD, change = tool === M.T_CHANGE;
  const hit = p.list.find(h => h.kind !== S.K_FLOOR && !(flat(h) && tool === M.T_FURNITURE) && !(run(t, h) && tool !== M.T_DELETE)), floor = p.floor, near = hit && !(floor && floor.dist < hit.dist - 0.02) ? hit : null;
  const empty = !near || near.kind === S.K_WALL ? emptyAt(t, level, floor && (!near || floor.dist < near.dist + 0.3) ? floor : null, tool) : 0;
  // A wall is a wall from its foot to its top. Only with Build, and only where walls meet, its foot and top are where the
  // next room begins: from above a corner is nothing but wall. A tap there still opens the wall's menu.
  const foot = near && near.kind === S.K_WALL && draws && (near.top || near.z < 300) && nearJoint(t, level, near), spot = foot ? near : floor;
  const grab = (id, h) => {
    const k = kindOf(t, id), at = { id, x: h.x, y: h.y, z: h.z ?? 0, dist: h.dist, top: h.top }, n = nameOf(t, id);
    if (k === S.K_WALL) { const e = freeEnd(t, level, id, h.x, h.y); return e < 0 ? { ...at, do: 'wall', arrow: 'move', text: 'Move wall' } : { ...at, do: 'end', end: e, arrow: 'end' + e, text: 'Stretch wall' }; }
    if (k === S.K_OPENING) { const o = rec(t, id), wall = t[o + 3], [s] = along(t, wall, h.x, h.y), g = Place ? Place.OpeningGrip(t, id, h.x, h.y) : -1; return { ...at, do: g < 0 ? 'slide' : 'edge', end: g, wall, from: s, arrow: g < 0 ? 'slide' : 'end' + g, text: g < 0 ? `Slide ${n}` : `Resize ${n}` }; }
    if (k === S.K_FURNITURE) { const end = Place ? Place.FurnitureGrip(t, id, h.x, h.y, 200) : -1; return { ...at, do: end >= 0 ? 'size' : 'piece', end, text: end >= 0 ? `Stretch ${n}` : `Move ${n}` }; }
    if (k === S.K_STAIR) return { ...at, do: 'stair', text: 'Move stairs' };
    if (k === S.K_ELECTRICAL) return { ...at, do: 'device', text: `Move ${n}` };
    return null;
  };
  if (tool === M.T_HOUSE) { const b = aimed(t, level, M.T_CHANGE, 0, p); return { do: 'house', id: b.id, was: b.do, text: M.KindName(tool, kind) }; } // things are outlined as in Change, so X, G and T work
  if (tool === M.T_DELETE) { const id = empty || near?.id || bareFloor(t, level, p); return id ? { do: 'delete', id, x: spot?.x, y: spot?.y, text: deleteText(t, [id]) } : { no: 'Nothing here to delete.' }; }
  if (near?.kind === S.K_ELECTRICAL) return grab(near.id, near);
  if (change) {
    const hole = empty && kindOf(t, empty) === S.K_FLOOR; if (empty && !hole) return grab(empty, floor); if (near) return grab(near.id, near); if (!floor) return { no: 'Point at the floor or a wall.' };
    return { do: 'spot', spot: hole ? empty : bareFloor(t, level, p), hole, x: floor.x, y: floor.y, z: 0, dist: floor.dist, text: hole ? 'Hole in the floor' : 'Floor' };
  }
  if (tool === M.T_DOOR || tool === M.T_WINDOW) {
    if (empty) return grab(empty, floor); if (!near) return { no: 'Point at a wall.' };
    if (near.kind !== S.K_WALL) return grab(near.id, near);
    const [s] = along(t, near.id, near.x, near.y); return { do: 'open', wall: near.id, x: near.x, y: near.y, z: near.z, from: s, top: near.top, dist: near.dist, text: '' };
  }
  if (tool === M.T_FURNITURE) {
    if (near && near.kind !== S.K_WALL) return grab(near.id, near);
    const q = near ?? floor; if (!q) return { no: 'Point at the floor or a wall.' }; return { do: M.SetOf(kind) >= 0 ? 'set' : 'place', x: q.x, y: q.y, z: 0, wall: near?.kind === S.K_WALL ? near.id : 0, text: '' };
  }
  if (tool === M.T_STAIRS) { if (near && near.kind !== S.K_WALL) return grab(near.id, near); const q = near ?? floor; return q ? { do: 'steps', x: q.x, y: q.y, z: 0, text: '' } : { no: 'Point at the floor or a wall.' }; }
  if (empty) return grab(empty, floor);
  if (near && !foot) return grab(near.id, near);
  if (!spot) return { no: 'Point at the floor or a wall.' };
  const c = corner(t, level, kind, spot.x, spot.y); return { do: 'draw', x: c.x, y: c.y, z: 0, snap: c.snap, raw: [spot.x, spot.y], corner: foot ? { ...near, id: near.id } : null, text: ['Room or wall from here', 'Slanted wall from here', 'Floor from here', 'Hole from here'][kind] };
}
/// Cables and pipes: they come and go with a press on Wiring and pipes, so the beam goes through them.
const run = (t, h) => h.kind === S.K_PLUMBING || (h.kind === S.K_ELECTRICAL && t[rec(t, h.id) + S.R_TYPE] === S.EL_CABLE);
/// The first corner of a room or wall that begins at (x, y).
export const cornerAt = (t, level, x, y) => corner(t, level, M.B_ROOM, x, y);
function bareFloor(t, level, p) { const f = p.list.find(h => h.kind === S.K_FLOOR); if (!f) return 0; const r = new Int32Array(4); return Room.RoomAt(t, level, f.x, f.y, r) === 0 ? f.id : 0; }
function corner(t, level, kind, x, y) { const xy = new Int32Array(2), hex = t[S.GRID_KIND]; hex ? Room.SnapWall(t, level, x, y, REACH, 0, xy) : Room.SnapCorner(t, level, x, y, REACH, step(t), xy); return { x: xy[0], y: xy[1], snap: onWall(t, level, xy[0], xy[1]) }; }
const onWall = (t, level, x, y) => { const s = new Float64Array(1); return records(t, S.K_WALL, level).some(w => R.WallDistance(t, w, x, y, s) < 2); };

export function deleteText(t, ids) {
  if (ids.length > 1) { const n = nameOf(t, ids[0]); return `Delete ${ids.length} ${n === 'stairs' ? n : /(f|fe)$/.test(n) ? n.replace(/fe?$/, 'ves') : n === 'switch' ? 'switches' : n + 's'}`; }
  const id = ids[0]; let s = 'Delete ' + nameOf(t, id); if (kindOf(t, id) !== S.K_WALL) return s; const on = records(t, S.K_OPENING).filter(o => t[o + 3] === id), w = on.filter(o => t[o + S.O_TYPE] === S.OP_WINDOW).length, d = on.length - w, l = [];
  if (w) l.push(w === 1 ? '1 window' : w + ' windows'); if (d) l.push(d === 1 ? '1 door' : d + ' doors'); return l.length ? s + ' and ' + l.join(', ') : s;
}

/// False while a part of the kernel this needs is not there. Only for work in progress.
const ready = what => ['draw', 'wall', 'end', 'delete'].includes(what) || (Place && (what !== 'set' || Sets));
/// Turns what was grabbed (g), where the beam is now (q: x, y on the stroke's plane, wall: another wall the beam meets) and whether it moved into a batch.
/// c: { turn, dir } extra turn by the T key and the last direction. Returns { code, ops, text, ids?, point?, got? }; ops empty = nothing to do.
export function plan(t, level, tool, kind, g, q, moved, c) {
  const ops = batch(), out = (code, text, more) => ({ code, ops, text, ...more }), dx = q.x - g.x, dy = q.y - g.y;
  if (!ready(g.do)) return out(R.NOTHING, M.KindName(tool, kind), { why: 'Not ready yet.', bad: true });
  switch (g.do) {
    case 'draw': {
      const xy = new Int32Array(2), hex = t[S.GRID_KIND];
      if (kind === M.B_ROOM && !hex || kind === M.B_FLOOR || kind === M.B_HOLE) Room.SnapCorner(t, level, q.x, q.y, REACH, step(t), xy);
      else if (kind === M.B_ROOM) Room.SnapWallTo(t, level, g.x, g.y, q.x, q.y, REACH, 0, xy);
      else T.SnapPoint(t, level, q.x, q.y, REACH, xy), t[S.GRID_KIND] || onWall(t, level, xy[0], xy[1]) || (xy[0] = Math.round(q.x / SNAP) * SNAP, xy[1] = Math.round(q.y / SNAP) * SNAP);
      if (g.only === 'wall' && !hex) { if (Math.abs(xy[0] - g.x) < Math.abs(xy[1] - g.y)) xy[0] = g.x; else xy[1] = g.y; } // "Wall from here" stays a wall
      const [x, y] = xy, w = Math.abs(x - g.x), h = Math.abs(y - g.y), more = { point: [x, y], snap: onWall(t, level, x, y), box: w && h && kind !== M.B_SLANTED ? [g.x, g.y, x, y] : null }; if (!w && !h) return { ...out(R.NOTHING, g.text), ...more, same: true }; if (g.only === 'room' && !(w && h)) return { ...out(R.BAD_SIZE, 'Room here', { why: 'Go further in both directions.' }), ...more };
      if (kind === M.B_FLOOR || kind === M.B_HOLE) { if (!w || !h) return { ...out(R.NOTHING, 'Drag to the opposite corner'), ...more }; return { ...out(Room.Floor(t, ops, level, g.x, g.y, x, y, kind === M.B_HOLE ? S.FLOOR_VOID : S.FLOOR_SOLID), `New ${kind === M.B_HOLE ? 'hole' : 'floor'} ${m1(w)} x ${m1(h)} m`), ...more }; }
      if (kind === M.B_ROOM && !hex && w && h) return { ...out(Room.Room(t, ops, level, g.x, g.y, x, y), `New room ${m1(w)} x ${m1(h)} m`, { already: 'That room is already there.' }), ...more };
      return { ...out(Room.Wall(t, ops, level, g.x, g.y, x, y, -1), `New wall ${m1(Math.hypot(w, h))} m`), ...more };
    }
    case 'wall': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const f = wallFrame(t, g.id), got = new Int32Array(1), d = Math.round((dx * f.nx + dy * f.ny) / STEP) * STEP, code = Room.MoveWallFar(t, ops, g.id, d, STEP, got); return out(ops[0] ? R.OK : code || R.NOTHING, got[0] ? `Move wall ${m1(Math.abs(got[0]))} m` : g.text, { why: code && code !== R.NOTHING ? R.Text(code) : ops[0] && got[0] !== d ? 'Joins the other wall.' : '' }); }
    case 'end': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const xy = new Int32Array(2), o = rec(t, g.id), e = g.end ? 3 : 5; Room.SnapWallTo(t, level, t[o + e], t[o + e + 1], q.x, q.y, REACH, step(t), xy); return out(Room.MoveWallEnd(t, ops, g.id, g.end, xy[0], xy[1]), `Wall ${m1(Math.hypot(xy[0] - t[o + e], xy[1] - t[o + e + 1]))} m`); }
    case 'open': {
      const door = tool === M.T_DOOR, high = !door && kind === 1, like = c.size, outer = t[rec(t, g.wall) + S.W_ROLE] === S.ROLE_EXTERIOR, z = like ? [like.sill, like.sill + like.height] : high ? [1350, 2100] : [0, 0]; let type = door ? (kind ? S.OP_PASSAGE : -1) : S.OP_WINDOW;
      if (door && outer && (like?.type === S.OP_ENTRY || like?.type === S.OP_BACKDOOR)) type = like.type; // Same again of a front door is a front door
      if (!moved) { const code = Place.OpeningSized(t, ops, level, g.x, g.y, type, like?.width ?? 0, like?.height ?? (high ? 750 : 0), like?.sill ?? (high ? 1350 : -1)); return out(code, openText(ops, code)); }
      const [s] = along(t, g.wall, q.x, q.y), a = Math.round(g.from / STEP) * STEP, b = Math.round(s / STEP) * STEP; if (door && Math.abs(b - a) > 1000) type = S.OP_PASSAGE; const code = Place.OpeningSpan(t, ops, g.wall, Math.min(a, b), Math.max(a, b), ...z, type); return out(code, openText(ops, code));
    }
    case 'slide': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const o = rec(t, g.id); let x = q.x, y = q.y; if (!q.wall || q.wall === g.wall) { const f = wallFrame(t, g.wall), s = along(t, g.wall, x, y)[0] - g.from + t[o + 4] + t[o + 5] / 2; x = f.x + f.ux * s; y = f.y + f.uy * s; } return out(Place.OpeningMove(t, ops, g.id, Math.round(x), Math.round(y)), `Slide ${nameOf(t, g.id)}`); }
    case 'edge': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const [s] = along(t, g.wall, q.x, q.y), code = Place.OpeningResize(t, ops, g.id, g.end, Math.round(s)); return out(code, openText(ops, code) || 'Resize'); }
    case 'place': {
      const list = M.ListOf(kind), info = new Int32Array(9), type = list < 0 ? M.PieceOf(kind) : Sets ? Sets.NextPiece(t, level, list, g.x, g.y, info) : -2, size = c.size ?? [0, 0]; if (type === -2) return out(R.NOTHING, M.KindName(tool, kind), { why: 'Not ready yet.', bad: true }); if (type < 0) return out(R.NOTHING, 'Nothing more on this list.', { why: 'Nothing more on this list.' }); const far = Math.hypot(dx, dy); let rot = -(100 + c.dir), code;
      if (moved && far > 250 && STRETCH.has(type)) code = Place.FurnitureSpan(t, ops, level, type, Math.round(g.x), Math.round(g.y), Math.round(q.x), Math.round(q.y), -(100 + c.dir));
      else { if (moved && far > 250) rot = facing(t, dx, dy); code = Place.Furniture(t, ops, level, type, Math.round(g.x), Math.round(g.y), rot, ...size); if (c.turn && ops[0]) { rot = (ops[HBEdit.OpAt(0) + 1 + S.U_ROT] + c.turn) % 360; ops[0] = 0; code = Place.Furniture(t, ops, level, type, Math.round(g.x), Math.round(g.y), rot, ...size); } }
      const w = ops[0] ? ops[HBEdit.OpAt(0) + 1 + S.U_W] : 0; const n = M.PieceName(type); return out(code, (list >= 0 && info[8] ? 'Extra: ' + n.toLowerCase() : n) + (STRETCH.has(type) && w && moved ? ` ${m1(w)} m` : '') + (list >= 0 && !info[8] ? `, ${info[0]} of ${info[1]}` : ''));
    }
    case 'piece': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const o = rec(t, g.id); return out(Place.FurnitureMove(t, ops, g.id, Math.round(t[o + 3] + dx), Math.round(t[o + 4] + dy), c.turn ? (t[o + S.U_ROT] + c.turn) % 360 : -(100 + t[o + S.U_ROT])), `Move ${nameOf(t, g.id)}`); }
    case 'size': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const code = Place.FurnitureStretch(t, ops, g.id, g.end, q.x, q.y); return out(code, `${M.PieceName(t[rec(t, g.id) + S.U_TYPE])}${ops[0] ? ` ${m1(ops[HBEdit.OpAt(0) + 1 + S.U_W])} m` : ''}`); }
    case 'steps': { const dir = moved && Math.hypot(dx, dy) > 300 ? facing(t, dx, dy) : c.turn ? (c.dir + c.turn) % 360 : -1; return out(Place.Stair(t, ops, level, Math.round(g.x), Math.round(g.y), dir), 'Stairs'); }
    case 'stair': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const o = rec(t, g.id); return out(Place.StairMove(t, ops, g.id, Math.round((t[o + 3] + dx) / 100) * 100, Math.round((t[o + 4] + dy) / 100) * 100, t[o + S.S_DIR]), 'Move stairs'); }
    case 'device': { if (!moved) return out(R.NOTHING, g.text, { tap: true }); const o = rec(t, g.id); return out(Place.DeviceMove(t, ops, g.id, Math.round(t[o + 3] + dx), Math.round(t[o + 4] + dy), t[o + S.R_Z0]), g.text); }
    case 'spot': return moved ? out(R.NOTHING, 'Nothing here to move', { bad: true, why: 'To draw a room or a wall, choose Build.' }) : out(R.NOTHING, g.text, { tap: true });
    case 'set': { const code = Sets.Furnish(t, ops, level, M.SetOf(kind), q.x, q.y); return out(code, M.KindName(tool, kind), { already: 'Nothing is missing here.', why: code === R.LOOSE ? 'Close the room with walls first.' : '' }); }
  }
  return out(R.NOTHING, '');
  function openText(ops, code) { const i = [...Array(ops[0]).keys()].find(i => ops[HBEdit.OpAt(i)] === HBEdit.OP_PUT && ops[HBEdit.OpAt(i) + 2] === S.K_OPENING), n = M.KindName(tool, kind); if (i === undefined) return n; const r = HBEdit.OpAt(i) + 1; return ['Door', 'Front door', 'Back door', kind && tool === M.T_WINDOW ? 'High window' : 'Window', 'Doorway'][ops[r + S.O_TYPE]] + ` ${m1(ops[r + S.O_WIDTH])} m`; }
}
export const facing = (t, dx, dy) => { const s = t[S.GRID_KIND] ? 30 : 90; return ((Math.round(Math.atan2(dy, dx) * 180 / Math.PI / s) * s) % 360 + 360) % 360; };
/// What Move in the menu takes hold of: the thing itself, by its middle; a wall by its line.
export function carried(t, id) {
  const o = rec(t, id), k = t[o + 1], at = { id, x: t[o + 3], y: t[o + 4], z: 0, carry: true, text: 'Move ' + nameOf(t, id) };
  if (k === S.K_OPENING) { const f = wallFrame(t, t[o + 3]), from = t[o + 4] + t[o + 5] / 2; return { ...at, do: 'slide', wall: t[o + 3], from, x: f.x + f.ux * from, y: f.y + f.uy * from }; }
  return { ...at, do: { [S.K_WALL]: 'wall', [S.K_FURNITURE]: 'piece', [S.K_STAIR]: 'stair' }[k] ?? 'device' };
}
/// T on something that stands there: next swing of a door, next direction of a piece.
export function turn(t, id) { if (!Place) return { code: R.NOTHING }; const ops = batch(), k = kindOf(t, id); if (k === S.K_OPENING) return { ops, code: Place.Hinge(t, ops, id) }; if (k === S.K_FURNITURE) return { ops, code: Place.FurnitureTurn(t, ops, id, t[S.GRID_KIND] ? 30 : 90) }; if (k === S.K_STAIR) { const o = rec(t, id); return { ops, code: Place.StairMove(t, ops, id, t[o + 3], t[o + 4], (t[o + S.S_DIR] + 90) % 360) }; } return null; }
export function remove(t, ids) { const ops = batch(); return { ops, code: Room.DeleteMany(t, ops, Int32Array.from(ids), ids.length) }; }
/// The house after ops, exactly as the referee would have it.
export function trial(t, ops) { const s = t.slice(), a = ops.slice(), back = batch(Math.max(1, ops[0])), code = HBEdit.Apply(s, a, back); const ids = new Set(), gone = []; for (let i = 0; i < a[0]; i++) { const id = a[HBEdit.OpAt(i) + 1]; if (rec(s, id) >= 0) { const o = rec(t, id); if (o < 0 || !HBStore.Same(t, o, s, rec(s, id))) ids.add(id); } else if (rec(t, id) >= 0) gone.push(id); } return { code, table: s, ids: [...ids], gone }; }
/// G: tool, kind and size of something that stands there.
export function sameAs(t, id) {
  const o = rec(t, id), k = t[o + 1]; if (k === S.K_WALL || k === S.K_FLOOR) return { tool: M.T_BUILD, kind: 0 }; if (k === S.K_STAIR) return { tool: M.T_STAIRS, kind: 0 };
  if (k === S.K_OPENING) { const y = t[o + S.O_TYPE], win = y === S.OP_WINDOW; return { tool: win ? M.T_WINDOW : M.T_DOOR, kind: win ? +(t[o + S.O_SILL] > 1100) : +(y === S.OP_PASSAGE), size: { width: t[o + S.O_WIDTH], height: t[o + S.O_HEIGHT], sill: t[o + S.O_SILL], type: y } }; }
  if (k === S.K_FURNITURE) for (let i = 0; i < M.Kinds(M.T_FURNITURE); i++) if (M.PieceOf(i) === t[o + S.U_TYPE]) return { tool: M.T_FURNITURE, kind: i, size: [t[o + S.U_W], t[o + S.U_D]] }; return null;
}
