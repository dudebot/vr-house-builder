// What the page asks about the house and what it does to it, in batches made by Core. No page elements here.
import * as K from '../kernel.js';
import { store, rec, list, levels, along, run, commit, attempt, set, say, select, newGroup, goLevel, emit } from './store.js';
import { rooms as findRooms } from './plan/rooms.js';
import { USES, nameOf, nameOfType } from './catalog.js';
const { HBSchema: S, HBStore, HBEdit, HBRules: R, HBRoom, HBPlace, HBSets } = K;

// ---------- rooms ----------
export const polyArea = p => { let a = 0; for (let i = 0; i < p.length; i++) { const [x, y] = p[i], [u, v] = p[(i + 1) % p.length]; a += x * v - u * y; } return Math.abs(a) / 2; };
export const inside = (p, x, y) => { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) { const [a, b] = p[i], [d, e] = p[j]; if (b > y !== e > y && x < (d - a) * (y - b) / (e - b) + a) c = !c; } return c; };
const pairs = p => !p?.length ? null : Array.isArray(p[0]) ? p : typeof p[0] === 'object' ? p.map(q => [q.x, q.y]) : Array.from({ length: p.length >> 1 }, (_, i) => [p[i * 2], p[i * 2 + 1]]);
let cache = { version: -1 };
/// Rooms of a level as { poly, area in mm2, use, tag: id of the name or 0, name, x, y }, largest first.
export function rooms(level = store.level) {
  if (cache.version !== store.version || cache.table !== store.table) cache = { version: store.version, table: store.table, of: new Map() }; if (cache.of.has(level)) return cache.of.get(level);
  let found = []; try { found = findRooms(store.table, level) ?? []; } catch (e) { console.warn('rooms', e); } const tags = list(S.K_ROOM, level), out = [];
  for (const r of found) {
    const poly = pairs(r.poly ?? r.polygon ?? r.points ?? r.outline ?? r.outer); if (!poly || poly.length < 3) continue; const tag = tags.find(t => inside(poly, t.x, t.y)); let x = tag?.x ?? r.x ?? r.cx, y = tag?.y ?? r.y ?? r.cy; if (x === undefined) [x, y] = middle(poly);
    const cut = (r.holes ?? []).map(pairs).filter(Boolean).reduce((n, h) => n + polyArea(h), 0); out.push({ poly, area: polyArea(poly) - cut, use: tag?.use ?? 0, guess: r.guess ?? 0, tag: tag?.id ?? 0, x: Math.round(x), y: Math.round(y) });
  }
  out.sort((a, b) => b.area - a.area); const count = {}, n = {}, what = r => r.use || r.guess; for (const r of out) count[what(r)] = (count[what(r)] ?? 0) + 1; for (const r of out) { const u = what(r); n[u] = (n[u] ?? 0) + 1; r.name = u ? USES[u] + (count[u] > 1 ? ' ' + n[u] : '') : 'Room ' + n[0]; } cache.of.set(level, out); return out;
}
function middle(p) { let x = 0, y = 0; for (const [a, b] of p) { x += a; y += b; } x /= p.length; y /= p.length; if (inside(p, x, y)) return [x, y]; const [a, b] = p[0]; for (const [dx, dy] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) if (inside(p, a + dx * 300, b + dy * 300)) return [a + dx * 300, b + dy * 300]; return p[0]; }
export const roomAt = (x, y, level = store.level) => rooms(level).filter(r => inside(r.poly, x, y)).at(-1) ?? null;
/// Floor of a level in mm2, holes taken off.
export function floorArea(level) { let a = 0; for (const f of list(S.K_FLOOR, level)) a += (f.type ? -1 : 1) * (f.x1 - f.x0 + (f.skewRight - f.skewLeft) / 2) * (f.y1 - f.y0); return Math.max(0, a); }
export function bounds(level = store.level) { let b = null; const add = (x, y) => { b ??= [x, y, x, y]; b = [Math.min(b[0], x), Math.min(b[1], y), Math.max(b[2], x), Math.max(b[3], y)]; }; for (const r of [...list(S.K_WALL, level), ...list(S.K_FLOOR, level)]) { add(r.x0, r.y0); add(r.x1, r.y1); } for (const r of list(S.K_FURNITURE, level)) add(r.x, r.y); return b; }
/// Advice of HBRules.Audit in plain words: { text, id }.
export function advice() { const l = new Int32Array(400), n = Math.min(200, R.Audit(store.table, l)); return Array.from({ length: n }, (_, i) => { const id = l[i * 2 + 1], s = R.AdviceText(l[i * 2]), r = id ? rec(id) : null; return { id, code: l[i * 2], text: s ? s[0].toUpperCase() + s.slice(1) + '.' : '', what: r ? nameOf(r) : 'House' }; }).filter(a => a.text); }
/// Shows something: its level, and selected.
export function show(id) { const r = rec(id); if (!r) return; if (r.kind === S.K_LEVEL) return goLevel(id); goLevel(r.level); select(id); }

// ---------- things ----------
const deg = a => ((Math.round(a / 15) * 15) % 360 + 360) % 360;
/// The rot HBPlace wants: turned by hand, or by itself with its back to the nearest wall.
export const autoRot = (rot = null) => rot === null || rot === undefined ? -(100 + 270) : deg(rot);
/// Puts a piece near a point. what: { type, style, width, depth, height, rot }. Returns its id or 0.
export function placePiece(what, x, y, { group = 0, level = store.level, quiet = false } = {}) {
  const make = (t, ops) => HBPlace.FurnitureAs(t, ops, level, what.type, what.style ?? 0, x, y, autoRot(what.rot), what.width ?? 0, what.depth ?? 0, what.height ?? 0); if (quiet && attempt(make).code) return 0;
  const ids = run(`${nameOfType(what.type)} placed`, make, group); return ids?.[0] ?? 0;
}
export const many = (n, word) => `${n} ${n === 1 ? word : /(s|x|ch|sh)$/.test(word) ? word + 'es' : /[^aeiou]y$/.test(word) ? word.slice(0, -1) + 'ies' : word + 's'}`;
const text = (ids, did) => ids.length === 1 ? `${nameOf(rec(ids[0]))} ${did}` : `${many(ids.length, 'thing')} ${did}`;
export const remove = ids => run(text(ids, 'deleted'), (t, ops) => HBRoom.DeleteMany(t, ops, Int32Array.from(ids), ids.length));
/// Furniture turns on its spot, doors swing another way, stairs climb another way. More than one piece turns about their middle.
export function turn(ids, by = 90) {
  const all = ids.map(i => rec(i)).filter(Boolean), pieces = all.filter(r => r.kind === S.K_FURNITURE), first = all[0]; if (!first) return;
  if (pieces.length > 1) { let cx = 0, cy = 0; for (const p of pieces) { cx += p.x / pieces.length; cy += p.y / pieces.length; } const c = HBStore.Cos(by), s = HBStore.Sin(by); return run(`${many(pieces.length, 'piece')} turned`, (t, ops) => { for (const p of pieces) { const r = HBEdit.AddCopy(ops, t, p.id), dx = p.x - cx, dy = p.y - cy; if (r < 0) return R.TOO_MUCH; ops[r + S.X0] = Math.round(cx + dx * c - dy * s); ops[r + S.Y0] = Math.round(cy + dx * s + dy * c); ops[r + S.U_ROT] = deg(p.facing + by); } }); }
  if (first.kind === S.K_FURNITURE) return run(`${nameOf(first)} turned`, (t, ops) => HBPlace.FurnitureTurn(t, ops, first.id, by)); if (first.kind === S.K_OPENING) return run('Door swings another way', (t, ops) => HBPlace.Hinge(t, ops, first.id));
  if (first.kind === S.K_STAIR) return run('Stairs turned', (t, ops) => HBPlace.StairMove(t, ops, first.id, first.x, first.y, deg(first.direction + by))); say('This does not turn.', true); return null;
}
const PIECES = [S.K_FURNITURE, S.K_ELECTRICAL];
export const canCopy = ids => ids.some(i => PIECES.includes(rec(i)?.kind) && !rec(i).auto);
/// Pieces as plain data around their middle, for copying within and between houses.
export function lift(ids) { const l = ids.map(i => rec(i)).filter(r => r?.kind === S.K_FURNITURE); if (!l.length) return null; const x = l.reduce((n, r) => n + r.x, 0) / l.length, y = l.reduce((n, r) => n + r.y, 0) / l.length; return { x: Math.round(x), y: Math.round(y), pieces: l.map(r => ({ type: r.type, style: r.style, width: r.width, depth: r.depth, height: r.height, rot: r.facing, x: Math.round(r.x - x), y: Math.round(r.y - y) })) }; }
/// Puts lifted pieces down around a point as one step. One piece slides to a free place, a group keeps its shape.
export function drop(what, x, y) {
  const p = what?.pieces; if (!p?.length) return []; let ids;
  if (p.length === 1) { const id = placePiece(p[0], x, y); ids = id ? [id] : []; } else ids = run(`${p.length} pieces placed`, (t, ops) => { for (const q of p) { const r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_FURNITURE, store.level); if (r < 0) return R.TOO_MUCH; ops.set([q.x + x, q.y + y, q.rot, q.type, q.width, q.depth, q.height, q.style ?? 0].map(Math.round), r + S.F); } }) ?? [];
  if (ids.length) select(ids); return ids;
}
export function duplicate(ids) {
  const all = ids.map(i => rec(i)).filter(Boolean), pieces = all.filter(r => r.kind === S.K_FURNITURE), r = all[0]; if (!r) return;
  if (pieces.length) { const w = lift(ids); if (pieces.length > 1) return drop(w, w.x + 400, w.y - 400); const p = pieces[0], c = HBStore.Cos(p.facing), s = HBStore.Sin(p.facing), step = p.width + 60; for (const k of [1, -1]) { const x = p.x - s * step * k, y = p.y + c * step * k; if (attempt((t, ops) => HBPlace.Furniture(t, ops, p.level, p.type, x, y, p.facing, p.width, p.depth)).code === 0) return drop(w, x, y); } return drop(w, p.x + c * (p.depth + 100), p.y + s * (p.depth + 100)); }
  if (r.kind === S.K_OPENING) { const w = rec(r.wall), a = along(w); for (const k of [1, -1]) { const s = r.offset + r.width / 2 + k * (r.width + 250), make = (t, ops) => { const c = HBPlace.OpeningSized(t, ops, r.level, w.x0 + a.ux * s, w.y0 + a.uy * s, r.type, r.width, r.height, r.sill); if (!c) { ops[2 + S.O_STYLE] = r.style; } return c; }; if (s > 0 && s < a.len && !attempt(make).code) { const got = run(`${nameOf(r)} placed`, make); if (got) select(got[0]); return got; } } return say('No room beside it on this wall.', true); }
  if (r.kind === S.K_ELECTRICAL && r.type) { const got = run(`${nameOf(r)} placed`, (t, ops) => { const o = HBEdit.AddCopy(ops, t, r.id); ops[o] = 0; ops[o + S.R_AUTO] = 0; for (const f of [S.X0, S.R_X1]) ops[o + f] += 400; }); if (got) select(got[0]); return got; }
  say('Only furniture, doors, windows and devices can be doubled.', true);
}
/// A place for a new door or window next to a point. type -1: the door that fits.
export function placeOpening(type, x, y, { style = 0, width = 0, height = 0, sill = -1 } = {}) { const ids = run(type === S.OP_WINDOW ? 'Window placed' : type === S.OP_PASSAGE ? 'Doorway placed' : 'Door placed', (t, ops) => HBPlace.OpeningAs(t, ops, store.level, x, y, type, style, width, height, sill)); if (ids?.length) select(ids[0]); return ids; }
/// Cuts a wall in two at a distance from its start.
export const splitWall = (id, s) => run('Wall cut in two', (t, ops) => { const w = HBRoom.Copy(t), log = HBRoom.NewLog(); return HBRoom.Split(w, log, id, s) ? HBRoom.Finish(t, w, log, ops) : R.OPENING_BLOCKS; });
/// What stands in a room.
export const inRoom = r => list(S.K_FURNITURE).filter(f => inside(r.poly, f.x, f.y)).map(f => f.id);
/// Names a room, or takes the name away with use 0.
export function nameRoom(room, use) {
  if (room.tag) return use ? set(room.tag, { use }, `Room is now: ${USES[use]}`) : remove([room.tag]); if (!use) return;
  return run(`Room is now: ${USES[use]}`, (t, ops) => { const r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_ROOM, store.level); ops.set([room.x, room.y, use], r + S.F); });
}
export const furnish = (room, kind) => run('Room furnished', (t, ops) => HBSets.Furnish(t, ops, store.level, kind, room.x, room.y));

// ---------- storeys ----------
/// A new empty level on top (up 1) or below (up -1).
export function addLevel(up = 1) {
  const all = levels(), top = all.at(-1), low = all[0], z = up > 0 ? top.elevation + top.height + 300 : low.elevation - low.height - (low.floorDepth || 300), ids = run(up > 0 ? 'Floor added' : 'Basement added', (t, ops) => { const r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_LEVEL, 0); ops.set([z, top.height, 300], r + S.F); }); if (ids) goLevel(ids[0]); return ids;
}
export function copyUp(everything) { const ids = run('Floor copied up', (t, ops) => HBRoom.CopyUp(t, ops, store.level, everything)); if (ids) { const all = levels(), k = all.findIndex(l => l.id === store.level); goLevel(all[k + 1]?.id); } return ids; }
/// Another room height: walls as high as the storey follow, and everything above moves up or down.
export function setLevel(id, { height, floorDepth, elevation }) {
  const l = rec(id), h = height ?? l.height, up = h - l.height; return run('Floor height changed', (t, ops) => {
    const put = (i, f, v) => { const r = HBEdit.AddCopy(ops, t, i); if (r >= 0) ops[r + f] = v; return r; }; let r = put(id, S.LV_HEIGHT, h); if (floorDepth !== undefined) ops[r + S.LV_DEPTH] = floorDepth; if (elevation !== undefined) ops[r + S.LV_ELEV] = elevation;
    if (up) { for (const w of list(S.K_WALL, id)) if (w.height === l.height && put(w.id, S.W_HEIGHT, h) < 0) return R.TOO_MUCH; for (const a of levels()) if (a.elevation > l.elevation) put(a.id, S.LV_ELEV, a.elevation + up); }
  });
}
/// A room of a given inner size beside the house, for those who type instead of drag.
export function roomBySize(w, d, x, y) { const wall = 170, b = bounds(); const ax = x ?? (b ? b[2] : 0), ay = y ?? (b ? b[1] : 0); const ids = run('Room built', (t, ops) => HBRoom.Room(t, ops, store.level, Math.round(ax), Math.round(ay), Math.round(ax + w + wall), Math.round(ay + d + wall))); if (ids) emit('fit'); return ids; }
export { commit, newGroup };
