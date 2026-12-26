// Lengths as people write them, dimension lines, and the strings of dimensions round a house.
import * as K from '../../kernel.js';
import { records } from '../../layout.js';
import { graph, cached } from './graph.js';
const { HBSchema: S } = K, PARTS = ['', '\u215B', '\u00BC', '\u215C', '\u00BD', '\u215D', '\u00BE', '\u215E'];

/// 3810 -> 12' 6" or 3.81 m. Eighths of an inch are as fine as anyone builds.
export function fmt(mm, units, fine = true) {
  if (units === 'm') return fine ? `${(mm / 1000).toFixed(Math.round(mm) % 10 ? 3 : 2)} m` : `${(mm / 1000).toFixed(1)} m`;
  const sign = mm < 0 ? '-' : '', e = Math.round(Math.abs(mm) / 25.4 * (fine ? 8 : 1)) * (fine ? 1 : 8), feet = Math.floor(e / 96), inch = Math.floor(e % 96 / 8), part = PARTS[e % 8];
  return `${sign}${feet ? feet + '\u2032 ' : ''}${inch || feet || !part ? inch : ''}${part}\u2033`;
}
export const fmtArea = (mm2, units) => units === 'm' ? `${(mm2 / 1e6).toFixed(1)} m\u00B2` : `${Math.round(mm2 / 92903.04)} sq ft`;
/// What someone typed, in mm, or NaN: 12  12.5  12'6"  12' 6 1/2"  6"  3.2m  320cm  3200mm. A bare number is feet or metres.
export function parse(text, units) {
  const s = text.trim().toLowerCase().replaceAll('\u2032', "'").replaceAll('\u2033', '"'), u = /^([\d.]+)\s*(mm|cm|m|ft|in)?$/.exec(s); if (u) return +u[1] * ({ mm: 1, cm: 10, m: 1000, ft: 304.8, in: 25.4 }[u[2]] ?? (units === 'm' ? 1000 : 304.8));
  const f = /^(?:([\d.]+)\s*')?\s*(?:([\d.]+)(?:\s+(\d+)\/(\d+))?\s*"?)?$/.exec(s); return f && (f[1] || f[2]) ? (+(f[1] ?? 0) * 12 + +(f[2] ?? 0) + (f[3] ? f[3] / f[4] : 0)) * 25.4 : NaN;
}

/// A dimension line between two points on the screen, with ticks and its text on it. off moves it to the left of a -> b; reach draws lines back to the points.
export function dimLine(c, look, ax, ay, bx, by, text, { off = 0, reach = false, color = look.dim, tight = false, chip = false } = {}) {
  const len = Math.hypot(bx - ax, by - ay); if (len < 2) return; const ux = (bx - ax) / len, uy = (by - ay) / len, nx = uy, ny = -ux;
  const px = ax + nx * off, py = ay + ny * off, qx = bx + nx * off, qy = by + ny * off, sign = Math.sign(off);
  c.strokeStyle = color; c.lineWidth = 0.9; c.beginPath(); c.moveTo(px, py); c.lineTo(qx, qy);
  if (reach) for (const [x, y] of [[ax, ay], [bx, by]]) { c.moveTo(x + nx * 5 * sign, y + ny * 5 * sign); c.lineTo(x + nx * (off + 5 * sign), y + ny * (off + 5 * sign)); }
  c.stroke(); c.lineWidth = 1.5; c.beginPath(); for (const [x, y] of [[px, py], [qx, qy]]) { c.moveTo(x - (ux + nx) * 3.6, y - (uy + ny) * 3.6); c.lineTo(x + (ux + nx) * 3.6, y + (uy + ny) * 3.6); } c.stroke();
  c.font = `500 11px ${look.font}`; const w = c.measureText(text).width; if (tight && w + 8 > len) return;
  let a = Math.atan2(uy, ux); if (a > Math.PI / 2 - 0.01 || a <= -Math.PI / 2 - 0.01) a += Math.PI; // read from below or from the right
  c.save(); c.translate((px + qx) / 2, (py + qy) / 2); c.rotate(a); c.textAlign = 'center';
  if (chip) { c.textBaseline = 'middle'; const away = w + 14 > len ? -13 : 0; c.fillStyle = look.bg; c.beginPath(); c.roundRect(-w / 2 - 5, away - 8.5, w + 10, 17, 5); c.fill(); c.fillStyle = color; c.fillText(text, 0, away + 0.5); }
  else { c.textBaseline = 'alphabetic'; c.fillStyle = color; c.fillText(text, 0, -4); }
  c.restore();
}

/// The strings of dimensions outside a level: [{ side: 0 south, 1 east, 2 north, 3 west, at, tiers: [[...]] }] along the axes, and { slanted: [[ax, ay, bx, by]] } for the rest.
/// Outside faces of the house and middles of inner walls, as builders measure.
export const strings = (t, level) => cached(t, 'strings' + level, () => {
  const g = graph(t, level); if (!g.edges.length) return { sides: [], slanted: [] };
  const all = g.edges.flatMap(e => [e.a.left, e.a.right, e.b.left, e.b.right]), lim = [Math.min(...all.map(p => p.y)), Math.max(...all.map(p => p.x)), Math.max(...all.map(p => p.y)), Math.min(...all.map(p => p.x))];
  const open = records(t, S.K_OPENING, level), sides = [], slanted = [];
  const free = (e, dx, dy) => { const w = e.w, s = (e.s0 + e.s1) / 2, x = w.x0 + w.ux * s, y = w.y0 + w.uy * s; return !g.edges.some(q => { const d = hit(q.w, x, y, dx, dy); return d > 1 && d < Infinity; }); };
  for (let side = 0; side < 4; side++) {
    const flat = side % 2 === 0, dx = [0, 1, 0, -1][side], dy = [-1, 0, 1, 0][side], along = p => flat ? p.x : p.y, joints = [], holes = [];
    for (const e of g.edges) {
      if (Math.abs(flat ? e.w.uy : e.w.ux) > 0.001 || !free(e, dx, dy)) continue;
      for (const h of [e.a, e.b]) {
        const out = -h.uy * dx + h.ux * dy > 0 ? h.left : h.right, more = h.from.out.filter(q => q !== h), on = more.some(q => Math.abs(q.ux + h.ux) + Math.abs(q.uy + h.uy) < 0.01);
        if (on && more.every(q => Math.abs(q.ux * h.uy - q.uy * h.ux) < 0.01 || q.ux * dx + q.uy * dy < 0)) { if (more.length > 1) joints.push(along(h.from)); } else joints.push(along(out));
      }
      for (const o of open) if (t[o + S.O_WALL] === e.w.id) for (const s of [t[o + S.O_OFFSET], t[o + S.O_OFFSET] + t[o + S.O_WIDTH]]) if (s >= e.s0 && s <= e.s1) holes.push(along({ x: e.w.x0 + e.w.ux * s, y: e.w.y0 + e.w.uy * s }));
    }
    const all = flat ? [lim[3], lim[1]] : [lim[0], lim[2]], tidy = l => l.sort((a, b) => a - b).filter((v, i, k) => !i || v - k[i - 1] > 15);
    const ends = tidy([...joints]), tiers = []; if (holes.length) tiers.push(tidy([ends[0], ends.at(-1), ...holes])); if (ends.length > 2) tiers.push(ends);
    sides.push({ side, at: lim[side], tiers, all });
  }
  // the far sides only say what the near ones do not
  for (const [far, near] of [[2, 0], [1, 3]]) { const said = new Set(sides[near].tiers.map(String)); sides[far].tiers = sides[far].tiers.filter(l => !said.has(String(l))); }
  for (const near of [0, 3]) sides[near].tiers.push(sides[near].all);
  for (const e of g.edges) { const w = e.w; if (!w.outer || Math.abs(w.ux) < 0.001 || Math.abs(w.uy) < 0.001) continue; for (const h of [e.a, e.b]) if (free(e, -h.uy, h.ux)) { slanted.push([h.left.x, h.left.y, h.twin.right.x, h.twin.right.y]); break; } }
  // dimensions of slanted walls stick out past the box of the house where such a wall reaches its edge: the strings there keep away
  for (const q of sides) q.away = slanted.some(l => [0, 2].some(i => Math.abs(l[i + (q.side % 2 ? 0 : 1)] - q.at) < 300));
  return { sides, slanted };
});
/// How far a ray from (x, y) along (dx, dy) goes until it meets the middle line of a wall; Infinity when it does not.
export function hit(w, x, y, dx, dy) {
  const c = dx * w.uy - dy * w.ux; if (Math.abs(c) < 1e-6) return Infinity; const px = w.x0 - x, py = w.y0 - y, s = (px * w.uy - py * w.ux) / c, k = (px * dy - py * dx) / c;
  return s > 0 && k > -1 && k < w.len + 1 ? s : Infinity;
}
