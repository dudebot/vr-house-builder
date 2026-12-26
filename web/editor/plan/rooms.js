// What the walls close in: every room of a level as a polygon along the inner faces of its walls, of any shape.
import * as K from '../../kernel.js';
import { records } from '../../layout.js';
import { graph, cached } from './graph.js';
const { HBSchema: S } = K;

export const area = p => { let a = 0; for (let i = 0, j = p.length - 1; i < p.length; j = i++) a += p[j].x * p[i].y - p[i].x * p[j].y; return a / 2; };
export function inside(p, x, y) { let on = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i].y > y) !== (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) on = !on; return on; }
export const box = p => ({ x0: Math.min(...p.map(q => q.x)), y0: Math.min(...p.map(q => q.y)), x1: Math.max(...p.map(q => q.x)), y1: Math.max(...p.map(q => q.y)) });
/// Distance to the nearest edge, negative outside.
export function depth(polys, x, y) {
  let d = Infinity, on = false;
  for (const p of polys) { for (let i = 0, j = p.length - 1; i < p.length; j = i++) { const a = p[j], b = p[i], dx = b.x - a.x, dy = b.y - a.y, k = Math.max(0, Math.min(1, ((x - a.x) * dx + (y - a.y) * dy) / (dx * dx + dy * dy || 1))); d = Math.min(d, Math.hypot(x - a.x - dx * k, y - a.y - dy * k)); } if (inside(p, x, y)) on = !on; }
  return on ? d : -d;
}

/// For everyone outside plan/: [{ poly, holes, line, area (mm2), x, y (a good point inside for a name), use, guess, tagId, walls: ids }], largest first.
/// poly is [[x, y], ...] in mm, counter-clockwise; holes are polygons of what stands free inside; line runs round the middle lines of the walls. use is what the room tag says, 0 without one; guess is what the furniture looks like, 0 when it says nothing.
export const rooms = (t, level) => cached(t, 'pairs' + level, () => closed(t, level).map(r => ({ ...r, poly: pairs(r.poly), holes: r.holes.map(pairs), line: pairs(r.line) })));
const pairs = p => p.map(q => [q.x, q.y]);
/// The same with points as { x, y }, as the drawing uses them.
export const closed = (t, level) => cached(t, 'rooms' + level, () => {
  const g = graph(t, level), seen = new Set(), faces = [], outsides = [];
  for (const e of g.edges) for (const start of [e.a, e.b]) {
    if (seen.has(start)) continue; const poly = [], line = [], walls = new Set(); let h = start;
    do {
      seen.add(h); line.push(h.from); walls.add(h.e.w.id); add(poly, h.left); add(poly, h.twin.right);
      const out = h.to.out; h = out[(h.twin.at + out.length - 1) % out.length];
    } while (h !== start);
    if (poly.length > 1 && same(poly[0], poly.at(-1))) poly.pop();
    if (area(line) > 1) { if (area(poly) > 1e4) faces.push({ poly, line, walls: [...walls], holes: [] }); } else outsides.push({ poly: poly.reverse(), from: start.from });
  }
  // walls that stand free inside a room take their space away from it
  for (const o of outsides) { const home = faces.filter(f => inside(f.line, o.from.x, o.from.y) && !f.line.includes(o.from)).sort((a, b) => area(a.line) - area(b.line))[0]; if (home && o.poly.length > 2) home.holes.push(o.poly); }
  const tags = records(t, S.K_ROOM, level), stuff = records(t, S.K_FURNITURE, level), list = [];
  for (const f of faces.sort((a, b) => area(b.poly) - area(a.poly))) {
    const has = o => inside(f.poly, t[o + S.X0], t[o + S.Y0]) && !f.holes.some(h => inside(h, t[o + S.X0], t[o + S.Y0])), tag = tags.find(has), things = stuff.filter(has);
    list.push({ poly: f.poly, line: f.line, holes: f.holes, walls: f.walls, area: area(f.poly) - f.holes.reduce((a, h) => a + Math.abs(area(h)), 0), use: tag === undefined ? 0 : t[tag + S.T_USE], tagId: tag === undefined ? 0 : t[tag], guess: guess(t, things), ...middle([f.poly, ...f.holes]) });
  }
  return list;
});
const same = (a, b) => Math.abs(a.x - b.x) + Math.abs(a.y - b.y) < 0.5;
function add(poly, p) { if (!poly.length || !same(poly.at(-1), p)) poly.push(p); }

/// The room at a point as closed() gives it, or null.
export const roomAt = (t, level, x, y) => closed(t, level).filter(r => depth([r.poly, ...r.holes], x, y) > 0).at(-1) ?? null;

/// The middle of the box where that is well inside, else the point farthest from every wall.
function middle(polys) {
  const b = box(polys[0]), cx = (b.x0 + b.x1) / 2, cy = (b.y0 + b.y1) / 2, size = Math.min(b.x1 - b.x0, b.y1 - b.y0); if (depth(polys, cx, cy) > size * 0.35) return { x: cx, y: cy };
  let best = { x: cx, y: cy, d: -Infinity }; const look = (x, y) => { const d = depth(polys, x, y); if (d > best.d + 1) best = { x, y, d }; };
  for (let i = 1; i < 16; i++) for (let j = 1; j < 16; j++) look(b.x0 + (b.x1 - b.x0) * i / 16, b.y0 + (b.y1 - b.y0) * j / 16);
  for (let s = Math.max(b.x1 - b.x0, b.y1 - b.y0) / 32; s > 20; s /= 2) { const { x, y } = best; for (const [i, j] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, -1], [1, -1], [-1, 1]]) look(x + i * s, y + j * s); }
  return { x: best.x, y: best.y };
}

const SAYS = [[S.FU_TOILET, S.USE_BATHROOM], [S.FU_SHOWER, S.USE_BATHROOM], [S.FU_BATH, S.USE_BATHROOM], [S.FU_CRIB, S.USE_NURSERY], [S.FU_STOVE, S.USE_KITCHEN], [S.FU_BED, S.USE_BEDROOM], [S.FU_BUNK_BED, S.USE_BEDROOM], [S.FU_SOFA, S.USE_LIVING], [S.FU_SECTIONAL, S.USE_LIVING],
  [S.FU_CAR, S.USE_GARAGE], [S.FU_FRIDGE, S.USE_KITCHEN], [S.FU_TABLE, S.USE_DINING], [S.FU_DESK, S.USE_STUDY], [S.FU_WASHER, S.USE_UTILITY], [S.FU_DRYER, S.USE_UTILITY], [S.FU_WATER_HEATER, S.USE_UTILITY], [S.FU_FURNACE, S.USE_UTILITY], [S.FU_WARDROBE, S.USE_CLOSET]];
function guess(t, things) { const has = new Set(things.map(o => t[o + S.U_TYPE])); for (const [type, use] of SAYS) if (has.has(type)) return use; return 0; }
export const USE_NAMES = ['Room', 'Bedroom', 'Bathroom', 'Kitchen', 'Living room', 'Dining room', 'Study', 'Utility', 'Hall', 'Closet', 'Garage', 'Nursery'];

/// Floor for a room of any shape, as records { x0, y0, x1, y1, type, skewLeft, skewRight }: cut into slabs between the heights of its corners.
/// Follows the middle lines of the walls, as floors made by HBRoom do.
export function slabs(line) {
  const ys = [...new Set(line.map(p => Math.round(p.y)))].sort((a, b) => a - b), out = [];
  for (let i = 1; i < ys.length; i++) {
    const y0 = ys[i - 1], y1 = ys[i], mid = (y0 + y1) / 2, cuts = []; if (y1 - y0 < 100) continue;
    for (let k = 0, j = line.length - 1; k < line.length; j = k++) { const a = line[j], b = line[k]; if ((a.y > mid) === (b.y > mid)) continue; const at = y => a.x + (b.x - a.x) * (y - a.y) / (b.y - a.y); cuts.push([at(mid), Math.round(at(y0)), Math.round(at(y1))]); }
    cuts.sort((a, b) => a[0] - b[0]);
    for (let k = 1; k < cuts.length; k += 2) { const [, l0, l1] = cuts[k - 1], [, r0, r1] = cuts[k], x1 = Math.max(r0, l0 + 100); out.push({ x0: l0, y0, x1, y1, type: S.FLOOR_SOLID, skewLeft: l1 - l0, skewRight: Math.max(r1, l1) - x1 }); }
  }
  return out;
}
