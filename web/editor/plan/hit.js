// What is under the pointer, and the handles of what is selected.
import * as K from '../../kernel.js';
import { records } from '../../layout.js';
import { graph, wallOf, toWall } from './graph.js';
import { inside, area } from './rooms.js';
import { footprint, floorPoly, devicePlace, holesOfStairs } from './draw.js';
const { HBSchema: S, HBStore } = K;

/// Ids under a point of the screen, what a click means first: opening, device, name, furniture (small before large), stairs, wall, rug, hole, floor.
export function stack(v, t, level, px, py, layers, labels, touch = false) {
  const [x, y] = v.toWorld(px, py), mm = (touch ? 14 : 6) / v.scale, found = [], put = (id, rank, on = true) => found.push([on ? rank : 5.5 + rank / 100, id]); // a near miss counts after everything that is really hit
  for (const o of records(t, S.K_OPENING, level)) {
    const p = toWall(wallOf(t, HBStore.Find(t, t[o + S.O_WALL])), x, y), half = t[HBStore.Find(t, t[o + S.O_WALL]) + S.W_THICK] / 2;
    if (Math.abs(p.off) <= half + mm && p.s >= t[o + S.O_OFFSET] - mm * 0.3 && p.s <= t[o + S.O_OFFSET] + t[o + S.O_WIDTH] + mm * 0.3) put(t[o], Math.abs(p.off) / 1e4, Math.abs(p.off) <= half + mm * 0.25);
  }
  if (layers.wiring) for (const o of records(t, S.K_ELECTRICAL, level)) if (t[o + S.R_TYPE] !== S.EL_CABLE) { const p = devicePlace(t, o, v.scale), [a, b] = v.toScreen(p.x, p.y), d = Math.hypot(a - px, b - py); if (d < (touch ? 18 : 10)) put(t[o], 1 + d / 100); }
  for (const l of labels) if (l.tagId && Math.abs(px - l.x) < l.w / 2 + 3 && Math.abs(py - l.y) < l.h / 2 + 3) put(l.tagId, 2);
  if (layers.furniture) for (const o of records(t, S.K_FURNITURE, level)) if (inside(footprint(t, o, Math.max(mm * 0.4, 5 / v.scale - Math.min(t[o + S.U_W], t[o + S.U_D]) / 2)), x, y)) put(t[o], (t[o + S.U_TYPE] === S.FU_RUG ? 6 : 3) + t[o + S.U_W] * t[o + S.U_D] / 1e8, inside(footprint(t, o), x, y));
  for (const o of records(t, S.K_STAIR, level)) if (inside(footprint(t, o), x, y)) put(t[o], 4);
  for (const w of graph(t, level).walls) { const p = toWall(w, x, y); if (p.d <= w.half + mm) put(w.id, 5 + p.d / 1e5, p.d <= w.half); }
  const stairs = holesOfStairs(t, level);
  for (const o of records(t, S.K_FLOOR, level)) if (inside(floorPoly(t, o), x, y)) put(t[o], t[o + S.FL_TYPE] === S.FLOOR_VOID ? stairs.has(t[o]) ? 7.5 : 7 : 8 + Math.abs(area(floorPoly(t, o))) / 1e12);
  return found.sort((a, b) => a[0] - b[0]).map(e => e[1]);
}
/// True for what a drag moves; a drag that starts on anything else draws a selection rectangle.
export function movable(t, id) { const o = HBStore.Find(t, id); if (o < 0) return false; if (t[o + S.KIND] === S.K_FLOOR) return t[o + S.FL_TYPE] === S.FLOOR_VOID && !holesOfStairs(t, t[o + S.LEVEL]).has(id); return t[o + S.KIND] !== S.K_PLUMBING && !(t[o + S.KIND] === S.K_ELECTRICAL && t[o + S.R_TYPE] === S.EL_CABLE); }

/// Everything a rectangle of the plan catches. crossing: what it touches, otherwise only what lies in it whole.
export function within(t, level, r, crossing, layers) {
  const ids = [], full = p => p.every(q => q.x >= r.x0 && q.x <= r.x1 && q.y >= r.y0 && q.y <= r.y1), frame = [{ x: r.x0, y: r.y0 }, { x: r.x1, y: r.y0 }, { x: r.x1, y: r.y1 }, { x: r.x0, y: r.y1 }];
  const cross = (a, b, c, d) => { const s = (p, q, k) => Math.sign((q.x - p.x) * (k.y - p.y) - (q.y - p.y) * (k.x - p.x)); return s(a, b, c) !== s(a, b, d) && s(c, d, a) !== s(c, d, b); };
  const touches = p => full(p) || p.some(q => inside(frame, q.x, q.y)) || (p.length > 2 && frame.some(q => inside(p, q.x, q.y))) || p.some((q, i) => frame.some((f, k) => cross(q, p[(i + 1) % p.length], f, frame[(k + 1) % 4]))), take = (id, p) => { if (crossing ? touches(p) : full(p)) ids.push(id); };
  for (const w of graph(t, level).walls) take(w.id, [{ x: w.x0, y: w.y0 }, { x: w.x1, y: w.y1 }]); const walls = new Set(ids);
  for (const o of records(t, S.K_OPENING, level)) if (!walls.has(t[o + S.O_WALL])) { const w = wallOf(t, HBStore.Find(t, t[o + S.O_WALL])); take(t[o], [0, t[o + S.O_WIDTH]].map(a => ({ x: w.x0 + w.ux * (t[o + S.O_OFFSET] + a), y: w.y0 + w.uy * (t[o + S.O_OFFSET] + a) }))); }
  if (layers.furniture) for (const o of records(t, S.K_FURNITURE, level)) take(t[o], footprint(t, o));
  for (const o of records(t, S.K_STAIR, level)) take(t[o], footprint(t, o));
  if (layers.wiring) for (const o of records(t, S.K_ELECTRICAL, level)) if (t[o + S.R_TYPE] !== S.EL_CABLE) take(t[o], [{ x: t[o + S.X0], y: t[o + S.Y0] }]);
  for (const o of records(t, S.K_ROOM, level)) take(t[o], [{ x: t[o + S.X0], y: t[o + S.Y0] }]);
  // floors only when they lie in it whole: a rectangle drawn inside a room is about what stands there
  const stairs = holesOfStairs(t, level); for (const o of records(t, S.K_FLOOR, level)) if (full(floorPoly(t, o)) && !stairs.has(t[o])) ids.push(t[o]);
  return ids;
}

const CURSORS = ['ew-resize', 'nesw-resize', 'ns-resize', 'nwse-resize'];
/// Resize cursor for a direction in the plan.
export const cursorFor = (ux, uy) => CURSORS[(Math.round(Math.atan2(uy, ux) / (Math.PI / 4)) % 4 + 4) % 4];
/// [{ name, x, y (screen), cursor, round? }] for the one selected thing.
export function handles(v, t, id) {
  const o = HBStore.Find(t, id); if (o < 0) return []; const kind = t[o + S.KIND], out = [], put = (name, x, y, cursor, more) => { const [a, b] = v.toScreen(x, y); out.push({ name, x: a, y: b, cursor, ...more }); };
  if (kind === S.K_WALL) { const w = wallOf(t, o); if (w.len * v.scale > 26) { put('end0', w.x0, w.y0, 'move', { round: true }); put('end1', w.x1, w.y1, 'move', { round: true }); } if (w.len * v.scale > 60) { put('slide', w.x0 + w.ux * w.len / 2, w.y0 + w.uy * w.len / 2, cursorFor(-w.uy, w.ux), { bar: Math.atan2(-w.uy, w.ux) }); } }
  else if (kind === S.K_OPENING) {
    const w = wallOf(t, HBStore.Find(t, t[o + S.O_WALL])), at = s => [w.x0 + w.ux * s, w.y0 + w.uy * s], a = t[o + S.O_OFFSET], b = a + t[o + S.O_WIDTH]; put('open0', ...at(a), cursorFor(w.ux, w.uy)); put('open1', ...at(b), cursorFor(w.ux, w.uy));
    if (t[o + S.O_TYPE] <= S.OP_BACKDOOR) { const side = t[o + S.O_HINGE] & 2 ? -1 : 1, [mx, my] = at((a + b) / 2), off = (w.half + 26 / v.scale) * side; put('flip', mx - w.uy * off, my + w.ux * off, 'pointer', { icon: 'flip' }); }
  } else if (kind === S.K_FURNITURE) {
    const r = t[o + S.U_ROT], fx = HBStore.Cos(r), fy = HBStore.Sin(r), w = t[o + S.U_W] / 2, d = t[o + S.U_D] / 2, x = t[o + S.X0], y = t[o + S.Y0], at = (u, n) => [x + fx * u - fy * n, y + fy * u + fx * n], small = Math.min(w, d) * v.scale, r9 = { reach: Math.min(9, small * 0.6) }; // a small piece must still have a middle to hold it by
    if (small > 7) { put('left', ...at(0, w), cursorFor(-fy, fx), r9); put('right', ...at(0, -w), cursorFor(-fy, fx), r9); put('front', ...at(d, 0), cursorFor(fx, fy), r9); } if (small > 13) { put('front left', ...at(d, w), cursorFor(fx - fy, fy + fx), r9); put('front right', ...at(d, -w), cursorFor(fx + fy, fy - fx), r9); }
    put('turn', ...at(d + 26 / v.scale, 0), 'grab', { icon: 'turn', from: v.toScreen(...at(d, 0)) });
  } else if (kind === S.K_STAIR) { const r = t[o + S.S_DIR], c = HBStore.Cos(r), s = HBStore.Sin(r), l = t[o + S.S_RUN]; put('turn', t[o + S.X0] + c * (l + 24 / v.scale), t[o + S.Y0] + s * (l + 24 / v.scale), 'grab', { icon: 'turn', from: v.toScreen(t[o + S.X0] + c * l, t[o + S.Y0] + s * l) }); }
  else if (kind === S.K_FLOOR && !t[o + S.FL_SKEW0] && !t[o + S.FL_SKEW1] && !holesOfStairs(t, t[o + S.LEVEL]).has(id)) floorPoly(t, o).forEach((p, i) => put('corner' + i, p.x, p.y, i % 2 ? 'nwse-resize' : 'nesw-resize'));
  return out;
}
