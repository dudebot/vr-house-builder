// The walls of a level as a graph: where they meet, and the exact corners of every piece where they do. Drawing and rooms both come from it,
// so a room's edge is always the face of the wall that is drawn.
import * as K from '../../kernel.js';
import { records } from '../../layout.js';
const { HBSchema: S } = K, JOIN = 60; // wall ends this near to each other are one corner, as in HBRoom

const memo = new WeakMap();
/// Keeps what make() works out for a table, until the table changes.
export function cached(t, key, make) {
  let m = memo.get(t); const now = t[S.REVISION] * 4096 + t[S.COUNT]; if (!m || m.now !== now) memo.set(t, m = { now, all: new Map() });
  if (!m.all.has(key)) m.all.set(key, make()); return m.all.get(key);
}

export function wallOf(t, o) {
  const x0 = t[o + S.X0], y0 = t[o + S.Y0], dx = t[o + S.X1] - x0, dy = t[o + S.Y1] - y0, len = Math.hypot(dx, dy) || 1;
  return { id: t[o], o, x0, y0, x1: t[o + S.X1], y1: t[o + S.Y1], len, ux: dx / len, uy: dy / len, half: t[o + S.W_THICK] / 2, outer: t[o + S.W_ROLE] === S.ROLE_EXTERIOR };
}
/// Distance from a wall's middle line and how far along it: { d, s, off }; off is signed, positive on its left.
export function toWall(w, x, y) {
  const px = x - w.x0, py = y - w.y0, s = px * w.ux + py * w.uy, c = Math.max(0, Math.min(w.len, s));
  return { s, off: py * w.ux - px * w.uy, d: Math.hypot(px - c * w.ux, py - c * w.uy) };
}

/// { walls, nodes: [{ x, y, out }], edges: [{ w, s0, s1, a, b }] }. a and b are the two directions of an edge: { from, to, ux, uy, left, right, twin },
/// left and right being the corners of the wall's faces where it starts. They are shared with the next wall, so nothing overlaps and nothing gapes.
export const graph = (t, level) => cached(t, 'graph' + level, () => build(t, level));
function build(t, level) {
  const walls = records(t, S.K_WALL, level).map(o => wallOf(t, o)), nodes = [], stops = walls.map(() => []);
  const node = (x, y) => { let n = nodes.find(n => Math.abs(n.x - x) + Math.abs(n.y - y) <= JOIN); if (!n) nodes.push(n = { x, y, out: [] }); return n; };
  walls.forEach((w, i) => { stops[i].push({ s: 0, n: node(w.x0, w.y0) }, { s: w.len, n: node(w.x1, w.y1) }); });
  // an end on the side of another wall cuts that wall in two; so does a crossing
  const ends = nodes.length;
  walls.forEach((w, i) => {
    for (const n of nodes.slice(0, ends)) {
      if (stops[i].some(e => e.n === n)) continue; const p = toWall(w, n.x, n.y); if (p.d > w.half + 5 || p.s < 1 || p.s > w.len - 1) continue;
      stops[i].push({ s: p.s, n }); if (Math.abs(p.off) > 1) n.on = w;
    }
    for (let j = 0; j < i; j++) {
      const q = walls[j], c = w.ux * q.uy - w.uy * q.ux; if (Math.abs(c) < 0.02) continue;
      const s = ((q.x0 - w.x0) * q.uy - (q.y0 - w.y0) * q.ux) / c, k = ((q.x0 - w.x0) * w.uy - (q.y0 - w.y0) * w.ux) / c;
      if (s < 105 || s > w.len - 105 || k < 105 || k > q.len - 105) continue;
      const n = node(w.x0 + w.ux * s, w.y0 + w.uy * s); if (!stops[i].some(e => e.n === n)) stops[i].push({ s, n }); if (!stops[j].some(e => e.n === n)) stops[j].push({ s: k, n });
    }
  });
  const edges = [];
  walls.forEach((w, i) => {
    stops[i].sort((a, b) => a.s - b.s);
    for (let k = 1; k < stops[i].length; k++) {
      const p = stops[i][k - 1], q = stops[i][k]; if (p.n === q.n || q.s - p.s < 1) continue;
      const e = { w, s0: p.s, s1: q.s }; e.a = { e, from: p.n, to: q.n, ux: w.ux, uy: w.uy, s: p.s }; e.b = { e, from: q.n, to: p.n, ux: -w.ux, uy: -w.uy, s: q.s }; e.a.twin = e.b; e.b.twin = e.a;
      p.n.out.push(e.a); q.n.out.push(e.b); edges.push(e);
    }
  });
  for (const n of nodes) corners(n);
  return { walls, nodes, edges, byId: new Map(walls.map(w => [w.id, w])) };
}

/// Goes round a joint and works out where the faces of neighbouring walls meet.
function corners(n) {
  const out = n.out.sort((a, b) => Math.atan2(a.uy, a.ux) - Math.atan2(b.uy, b.ux)); n.fill = [];
  out.forEach((h, i) => { h.at = i; });
  const base = (h, side) => { const w = h.e.w, x = w.x0 + w.ux * h.s, y = w.y0 + w.uy * h.s; return { x: x - h.uy * w.half * side, y: y + h.ux * w.half * side }; };
  out.forEach((h, i) => {
    const g = out[(i + 1) % out.length], p = base(h, 1), q = base(g, -1), c = h.ux * g.uy - h.uy * g.ux; h.left = p; g.right = q; if (g === h) return;
    if (Math.abs(c) > 0.03) {
      const s = ((q.x - p.x) * g.uy - (q.y - p.y) * g.ux) / c, k = ((q.x - p.x) * h.uy - (q.y - p.y) * h.ux) / c, inner = c > 0;
      const reach = inner ? Math.min(h.e.s1 - h.e.s0, g.e.s1 - g.e.s0) : 5 * Math.max(h.e.w.half, g.e.w.half);
      if (Math.abs(s) <= reach && Math.abs(k) <= reach) { h.left = g.right = { x: p.x + h.ux * s, y: p.y + h.uy * s }; return; }
    }
    if (Math.hypot(p.x - q.x, p.y - q.y) > 1) n.fill.push({ poly: [n, p, q], id: h.e.w.id, outer: h.e.w.outer }); // walls of unequal thickness in one line, or a corner too sharp to point
  });
  // where a wall ends on the side of another, the middle of the joint belongs to the one that goes on
  const on = out.find(h => out.some(g => g.ux * h.ux + g.uy * h.uy < -0.9999)); if (!on) return;
  for (const h of out) if (Math.abs(h.ux * on.uy - h.uy * on.ux) > 0.03) { h.flat = true; n.fill.push({ poly: [n, h.right, h.left], id: on.e.w.id, outer: on.e.w.outer }); }
}

/// The solid parts of the walls, without the openings, as polygons: [{ id, outer, poly }].
export const solids = (t, level) => cached(t, 'solid' + level, () => {
  const g = graph(t, level), out = [], holes = new Map();
  for (const o of records(t, S.K_OPENING, level)) { const l = holes.get(t[o + S.O_WALL]) ?? []; l.push([t[o + S.O_OFFSET], t[o + S.O_OFFSET] + t[o + S.O_WIDTH]]); holes.set(t[o + S.O_WALL], l); }
  for (const e of g.edges) {
    const w = e.w; let s = e.s0; const cut = (holes.get(w.id) ?? []).filter(h => h[1] > e.s0 && h[0] < e.s1).sort((a, b) => a[0] - b[0]);
    const face = (s, side) => ({ x: w.x0 + w.ux * s - w.uy * w.half * side, y: w.y0 + w.uy * s + w.ux * w.half * side });
    const part = (a, b) => {
      if (b - a < 1) return; const end = h => h.flat ? [h.left, h.right] : [h.left, h.from, h.right], poly = a === e.s0 ? end(e.a) : [face(a, 1), face(a, -1)];
      poly.push(...(b === e.s1 ? end(e.b) : [face(b, -1), face(b, 1)])); out.push({ id: w.id, outer: w.outer, poly });
    };
    for (const [a, b] of cut) { part(s, Math.max(s, a)); s = Math.max(s, b); } part(s, e.s1);
  }
  for (const n of g.nodes) out.push(...n.fill);
  return out;
});
