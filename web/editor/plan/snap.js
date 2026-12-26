// Finer than Core's snapping, because a mouse is: lines up with what is around, and says how far away it is.
import * as K from '../../kernel.js';
import { records } from '../../layout.js';
import { graph, wallOf, toWall } from './graph.js';
import { box, roomAt } from './rooms.js';
import { footprint, stepFor } from './draw.js';
import { hit } from './dims.js';
const { HBSchema: S, HBStore, HBGrid } = K;

/// The step things move in: finer the closer you look, never below 1 cm.
export const step = (t, scale) => { const g = t[S.GRID_SIZE]; for (const s of [g / 10, g / 5, g / 2, g]) if (s >= 10 && s % 1 === 0 && s * scale >= 3.5) return s; return stepFor(scale, g, 3.5); };
export const round = (v, s) => Math.round(v / s) * s;

/// Lines a box up with furniture, walls and the room round it. b: a box, axes: which way it may still move. The answer is dx, dy, lines and gaps:
/// dx or dy is null when nothing is near. lines: [[x0, y0, x1, y1]] in the plan; gaps: pairs of equal distances.
export function alignBox(t, level, skip, b, tol, axes = 'xy') {
  const others = [...records(t, S.K_FURNITURE, level).filter(o => t[o + S.U_TYPE] !== S.FU_RUG), ...records(t, S.K_STAIR, level)].filter(o => !skip.has(t[o])).map(o => box(footprint(t, o))), g = graph(t, level), lines = [], gaps = [], res = { dx: null, dy: null, lines, gaps };
  const room = roomAt(t, level, (b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2), rb = room && box(room.poly);
  for (const k of axes) {
    const l = k === 'x' ? ['x0', 'x1', 'y0', 'y1'] : ['y0', 'y1', 'x0', 'x1'], [a0, a1, c0, c1] = l, mid = (b[a0] + b[a1]) / 2; let best = null; const look = (d, rank, more) => { if (Math.abs(d) <= tol && (!best || Math.abs(d) + rank < Math.abs(best.d) + best.rank)) best = { d, rank, ...more }; }, near = q => Math.max(q[c0] - b[c1], b[c0] - q[c1], 0) < 4000;
    for (const q of others) if (near(q)) { const m = (q[a0] + q[a1]) / 2; look(m - mid, tol * 0.15, { at: m, q }); for (const e of [q[a0], q[a1]]) for (const f of [b[a0], b[a1]]) look(e - f, 0, { at: e, q }); }
    const faces = []; for (const w of g.walls) if (Math.abs(k === 'x' ? w.ux : w.uy) < 0.001) { const at = k === 'x' ? w.x0 : w.y0, lo = k === 'x' ? Math.min(w.y0, w.y1) : Math.min(w.x0, w.x1), hi = k === 'x' ? Math.max(w.y0, w.y1) : Math.max(w.x0, w.x1); if (hi > b[c0] && lo < b[c1]) for (const s of [-1, 1]) { const face = at + s * w.half; faces.push({ [a0]: Math.min(face, at), [a1]: Math.max(face, at), [c0]: lo, [c1]: hi, wall: true }); } }
    if (rb) look((rb[a0] + rb[a1]) / 2 - mid, tol * 0.3, { at: (rb[a0] + rb[a1]) / 2, q: rb });
    // the same distance to both neighbours, or the distance the neighbour keeps to its own
    const row = [...others, ...faces].filter(q => q[c1] > b[c0] && q[c0] < b[c1]), left = row.filter(q => q[a1] <= mid - (b[a1] - b[a0]) * 0.3).sort((p, q) => q[a1] - p[a1]), right = row.filter(q => q[a0] >= mid + (b[a1] - b[a0]) * 0.3).sort((p, q) => p[a0] - q[a0]);
    if (left[0] && right[0]) look((left[0][a1] + right[0][a0]) / 2 - mid, tol * 0.25, { gap: d => [[left[0][a1], b[a0] + d], [b[a1] + d, right[0][a0]]] });
    if (left[1] && !left[0].wall && left[0][a0] > left[1][a1]) { const w = left[0][a0] - left[1][a1]; look(left[0][a1] + w - b[a0], tol * 0.2, { gap: d => [[left[1][a1], left[0][a0]], [left[0][a1], b[a0] + d]] }); }
    if (right[1] && !right[0].wall && right[1][a0] > right[0][a1]) { const w = right[1][a0] - right[0][a1]; look(right[0][a0] - w - b[a1], tol * 0.2, { gap: d => [[b[a1] + d, right[0][a0]], [right[0][a1], right[1][a0]]] }); }
    if (!best) continue; res['d' + k] = best.d; const c = (b[c0] + b[c1]) / 2;
    if (best.gap) for (const [p, q] of best.gap(best.d)) gaps.push(k === 'x' ? [p, c, q, c] : [c, p, c, q]); else { const lo = Math.min(b[c0], best.q[c0]), hi = Math.max(b[c1], best.q[c1]); lines.push(k === 'x' ? [best.at, lo, best.at, hi] : [lo, best.at, hi, best.at]); }
  }
  return res;
}
/// Lines a point up with the ends of walls: { x, y, lines }, x or y unchanged when none is near.
export function alignPoint(t, level, skip, x, y, tol, axes = 'xy') {
  let bx = tol, by = tol, nx = null, ny = null; for (const n of graph(t, level).nodes) { if (n.out.every(h => skip.has(h.e.w.id))) continue; if (axes.includes('x') && Math.abs(n.x - x) < bx) { bx = Math.abs(n.x - x); nx = n; } if (axes.includes('y') && Math.abs(n.y - y) < by) { by = Math.abs(n.y - y); ny = n; } }
  const px = nx ? nx.x : x, py = ny ? ny.y : y; return { x: px, y: py, onX: !!nx, onY: !!ny, lines: [nx && [px, nx.y, px, py], ny && [ny.x, py, px, py]].filter(l => l && Math.hypot(l[2] - l[0], l[3] - l[1]) > 1) };
}

/// The free end of a wall that starts at (x0, y0): on a wall end or wall that is near, else straight or at 45 degrees when nearly so (strict: always),
/// in steps, lined up with other wall ends. Gives { x, y, on: an existing wall is there, lines }.
export function wallPoint(t, level, x0, y0, x, y, tol, size, strict) {
  const g = graph(t, level); let n = null, best = tol; if (!strict) for (const q of g.nodes) { const d = Math.hypot(q.x - x, q.y - y); if (d < best && Math.hypot(q.x - x0, q.y - y0) > 1) { best = d; n = q; } } if (n) return { x: n.x, y: n.y, on: true, lines: [] };
  const len = Math.hypot(x - x0, y - y0), turn = t[S.GRID_KIND] === HBGrid.HEX ? 30 : 45, a = Math.atan2(y - y0, x - x0) * 180 / Math.PI, b = Math.round(a / turn) * turn;
  if (strict || (len * Math.abs(Math.sin((a - b) * Math.PI / 180)) < tol * 1.3 && Math.abs(a - b) < 12)) {
    const ux = Math.round(Math.cos(b * Math.PI / 180) * 1e12) / 1e12, uy = Math.round(Math.sin(b * Math.PI / 180) * 1e12) / 1e12, want = (x - x0) * ux + (y - y0) * uy; let s = round(want, size), on = false, near = tol, lines = [];
    for (const w of g.walls) { const d = hit(w, x0, y0, ux, uy); if (d > 100 && Math.abs(d - want) < near) { near = Math.abs(d - want); s = d; on = true; } }
    if (!on) { const q = alignPoint(t, level, new Set(), x0 + ux * want, y0 + uy * want, tol * 0.8, Math.abs(ux) < 0.01 ? 'y' : 'x'); if (q.onX) { s = (q.x - x0) / ux; lines = q.lines; } else if (q.onY) { s = (q.y - y0) / uy; lines = q.lines; } }
    return { x: Math.round(x0 + ux * s), y: Math.round(y0 + uy * s), on, lines };
  }
  const q = pointOn(t, level, x, y, tol); if (q) return { ...q, on: true, lines: [] }; const p = alignPoint(t, level, new Set(), x, y, tol * 0.8); return { x: p.onX ? p.x : round(x, size), y: p.onY ? p.y : round(y, size), on: false, lines: p.lines };
}
/// The start of a wall or the corner of a room: a wall end, a wall, or the grid.
export function startPoint(t, level, x, y, tol, size) { const n = graph(t, level).nodes.map(q => [Math.hypot(q.x - x, q.y - y), q]).sort((a, b) => a[0] - b[0])[0]; if (n && n[0] < tol * 1.2) return { x: n[1].x, y: n[1].y, on: true, lines: [] }; const w = pointOn(t, level, x, y, tol, size); if (w) return { ...w, on: true, lines: [] }; const p = alignPoint(t, level, new Set(), x, y, tol * 0.8); return { x: p.onX ? p.x : round(x, size), y: p.onY ? p.y : round(y, size), on: false, lines: p.lines }; }
function pointOn(t, level, x, y, tol, size = 10) { let best = tol, at = null; for (const w of graph(t, level).walls) { const p = toWall(w, x, y); if (p.d > best + w.half || p.s < 0 || p.s > w.len) continue; best = p.d; const s = Math.max(0, Math.min(w.len, w.ux && w.uy ? round(p.s, size) : p.s)); at = { x: Math.round(w.ux ? w.uy ? w.x0 + w.ux * s : round(x, size) : w.x0), y: Math.round(w.uy ? w.ux ? w.y0 + w.uy * s : round(y, size) : w.y0) }; } return at; }

/// What a tape measure holds on to: corners of walls, sides of openings, corners of furniture; else the point itself.
export function tapePoint(t, level, x, y, tol) {
  let best = tol, at = { x, y }; const look = (px, py) => { const d = Math.hypot(px - x, py - y); if (d < best) { best = d; at = { x: px, y: py, on: true }; } };
  for (const e of graph(t, level).edges) for (const p of [e.a.left, e.a.right, e.b.left, e.b.right]) look(p.x, p.y);
  for (const o of records(t, S.K_OPENING, level)) { const w = wallOf(t, HBStore.Find(t, t[o + S.O_WALL])); for (const s of [t[o + S.O_OFFSET], t[o + S.O_OFFSET] + t[o + S.O_WIDTH]]) for (const n of [w.half, -w.half]) look(w.x0 + w.ux * s - w.uy * n, w.y0 + w.uy * s + w.ux * n); }
  for (const o of [...records(t, S.K_FURNITURE, level), ...records(t, S.K_STAIR, level)]) for (const p of footprint(t, o)) look(p.x, p.y);
  if (at.on) return at; for (const w of graph(t, level).walls) { const p = toWall(w, x, y), d = Math.abs(Math.abs(p.off) - w.half); if (p.s > 0 && p.s < w.len && d < best) { best = d; const n = Math.sign(p.off || 1) * w.half; at = { x: w.x0 + w.ux * p.s - w.uy * n, y: w.y0 + w.uy * p.s + w.ux * n, on: true }; } }
  return at;
}

/// How far it is from a point to the next wall face or piece of furniture along (dx, dy); Infinity when there is nothing.
export function reach(t, level, skip, x, y, dx, dy, things = true) {
  let best = Infinity; for (const w of graph(t, level).walls) { if (skip.has(w.id)) continue; const across = Math.abs(dx * w.uy - dy * w.ux); if (across < 0.2) continue; const d = hit(w, x, y, dx, dy) - w.half / across; if (d > -w.half && d < best) best = Math.max(0, d); }
  if (things) for (const o of [...records(t, S.K_FURNITURE, level), ...records(t, S.K_STAIR, level)]) { if (skip.has(t[o]) || t[o + S.U_TYPE] === S.FU_RUG) continue; const p = footprint(t, o); for (let i = 0; i < 4; i++) { const a = p[i], b = p[(i + 1) % 4], ex = b.x - a.x, ey = b.y - a.y, c = dx * ey - dy * ex; if (Math.abs(c) < 1e-6) continue; const s = ((a.x - x) * ey - (a.y - y) * ex) / c, k = ((a.x - x) * dy - (a.y - y) * dx) / c; if (s >= -1 && k >= 0 && k <= 1 && s < best) best = Math.max(0, s); } }
  return best;
}
/// The distances worth showing round a thing: [[x0, y0, x1, y1]] in the plan.
export function around(t, level, id) {
  const o = HBStore.Find(t, id), kind = t[o + S.KIND], out = [], skip = new Set([id]), go = (x, y, dx, dy, things) => { const d = reach(t, level, skip, x, y, dx, dy, things); if (d > 5 && d < 15000) out.push([x, y, x + dx * d, y + dy * d]); };
  if (kind === S.K_FURNITURE) { const p = footprint(t, o); for (let i = 0; i < 4; i++) { const a = p[i], b = p[(i + 1) % 4], l = Math.hypot(b.x - a.x, b.y - a.y), dx = (b.y - a.y) / l, dy = -(b.x - a.x) / l, cx = (a.x + b.x) / 2, cy = (a.y + b.y) / 2, out = dx * (cx - t[o + S.X0]) + dy * (cy - t[o + S.Y0]) > 0 ? 1 : -1; go(cx, cy, dx * out, dy * out, true); } }
  else if (kind === S.K_WALL) { const w = wallOf(t, o), x = w.x0 + w.ux * w.len / 2, y = w.y0 + w.uy * w.len / 2; for (const k of [1, -1]) go(x - w.uy * w.half * k, y + w.ux * w.half * k, -w.uy * k, w.ux * k, false); }
  else if (kind === S.K_OPENING) {
    const w = wallOf(t, HBStore.Find(t, t[o + S.O_WALL])), a = t[o + S.O_OFFSET], b = a + t[o + S.O_WIDTH]; let lo = 0, hi = w.len; const at = (s, n) => [w.x0 + w.ux * s - w.uy * n, w.y0 + w.uy * s + w.ux * n], off = w.half;
    for (const e of graph(t, level).edges) if (e.w.id === w.id) for (const h of [e.a, e.b]) for (const s of [toWall(w, h.left.x, h.left.y).s, toWall(w, h.right.x, h.right.y).s]) { if (s <= a && s > lo) lo = s; if (s >= b && s < hi) hi = s; }
    for (const q of records(t, S.K_OPENING, level)) if (q !== o && t[q + S.O_WALL] === w.id) { const s0 = t[q + S.O_OFFSET], s1 = s0 + t[q + S.O_WIDTH]; if (s1 <= a && s1 > lo) lo = s1; if (s0 >= b && s0 < hi) hi = s0; }
    if (a - lo > 5) out.push([...at(lo, off), ...at(a, off)]); if (hi - b > 5) out.push([...at(b, off), ...at(hi, off)]);
  }
  return out;
}
