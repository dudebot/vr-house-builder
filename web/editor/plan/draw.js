// The plan as a drawing. paint() works on a canvas and on SvgPen alike; c is the pen, v the view (see plan.js), t the house, o what to show. Returns where the names of rooms ended up.
import * as K from '../../kernel.js';
import { records } from '../../layout.js';
import { graph, solids, wallOf, cached } from './graph.js';
import { closed, depth, box, USE_NAMES } from './rooms.js';
import { symbol, paint as paintSymbol, overhead } from './symbols.js';
import { fmt, fmtArea, dimLine, strings } from './dims.js';
import { drawRecord } from './core-symbol.js';
const { HBSchema: S, HBStore, HBGeom, HBRoom, HBCatalog } = K, RAD = Math.PI / 180;

// ---------- colours: CSS variables --plan-<name> on the canvas, else those of the page, else these ----------
const LIGHT = { bg: '#fbfaf7', wall: '#2a2e35', line: '#4d545e', thin: '#a3a9b2', dim: '#6a727e', accent: '#0f6fd1', fill: '#ffffff', shade: '#eceef1', floor: '#f3efe7', grid: '#f1eee8', 'grid-strong': '#dfdbd1', text: '#2a2e35', bad: '#c43225', glass: '#6fa9d8', cold: '#2f7fd6', hot: '#d8483a', drain: '#8a7355', vent: '#8d95a0', wire: '#c07f00', tint: '1', font: 'system-ui, "Segoe UI", sans-serif' };
const DARK = { bg: '#14171b', wall: '#cfd5dd', line: '#99a2ae', thin: '#59626e', dim: '#8f99a6', accent: '#58a8ff', fill: '#262b32', shade: '#333a43', floor: '#1d2126', grid: '#1b1f24', 'grid-strong': '#252a31', text: '#e6eaef', bad: '#ff7d70', glass: '#6db3ea', cold: '#4c9df2', hot: '#ff7364', drain: '#b89b76', vent: '#9aa3ae', wire: '#eab23c', tint: '1.3', font: LIGHT.font };
const PAGE = { bg: 'paper', floor: 'floor', grid: 'grid', 'grid-strong': 'line', wall: 'ink', text: 'ink', line: 'soft', dim: 'soft', accent: 'select', fill: 'panel', bad: 'bad' };
export function readLook(element) {
  const css = getComputedStyle(element), scheme = element.closest('[data-theme]')?.dataset.theme, dark = scheme ? scheme === 'dark' : /^(only )?(light|dark)$/.test(css.colorScheme) ? css.colorScheme.endsWith('dark') : matchMedia('(prefers-color-scheme: dark)').matches, look = { dark };
  for (const n of Object.keys(LIGHT)) look[n] = css.getPropertyValue('--plan-' + n).trim() || (PAGE[n] && css.getPropertyValue('--' + PAGE[n]).trim()) || (dark ? DARK : LIGHT)[n]; return look;
}
export const PAPER = { ...LIGHT, bg: '#ffffff', floor: '#faf8f4', dark: false };
// what a room is for, as a hue
const TINT = [null, [231, 60], [190, 70], [28, 80], [120, 38], [45, 80], [268, 45], [210, 12], [40, 15], [330, 25], [210, 8], [340, 65]];
const rgb = (h, s, l) => [0, 8, 4].map(n => { const k = (n + h / 30) % 12, a = s / 100 * Math.min(l, 100 - l) / 100; return Math.round(255 * (l / 100 - a * Math.max(-1, Math.min(k - 3, 9 - k, 1)))); }).join(', ');
const tint = (use, look, k = 1) => TINT[use] ? `rgba(${rgb(...TINT[use], look.dark ? 60 : 50)}, ${(0.1 * look.tint * k).toFixed(3)})` : null;
/// a over b by a share k, as a plain colour that any SVG program knows.
const mix = (a, b, k) => { const n = c => /^#([0-9a-f]{6})$/i.exec(c)?.[1], x = n(a), y = n(b); return x && y ? '#' + [0, 2, 4].map(i => Math.round(parseInt(x.slice(i, i + 2), 16) * k + parseInt(y.slice(i, i + 2), 16) * (1 - k)).toString(16).padStart(2, '0')).join('') : `color-mix(in srgb, ${a} ${k * 100}%, ${b})`; };
export const fade = (c, a) => { const m = /^#([0-9a-f]{6})$/i.exec(c); return m ? `rgba(${[0, 2, 4].map(i => parseInt(m[1].slice(i, i + 2), 16)).join(', ')}, ${a})` : `color-mix(in srgb, ${c} ${a * 100}%, transparent)`; };

const trace = (c, v, poly) => { poly.forEach((p, i) => { const [x, y] = v.toScreen(p.x, p.y); i ? c.lineTo(x, y) : c.moveTo(x, y); }); c.closePath(); };
/// Corners of a floor or a hole.
export const floorPoly = (t, o) => [{ x: t[o + S.X0], y: t[o + S.Y0] }, { x: t[o + S.X1], y: t[o + S.Y0] }, { x: t[o + S.X1] + t[o + S.FL_SKEW1], y: t[o + S.Y1] }, { x: t[o + S.X0] + t[o + S.FL_SKEW0], y: t[o + S.Y1] }];
/// Corners of what stands on the floor: furniture and stairs.
export function footprint(t, o, grow = 0) {
  const stair = t[o + S.KIND] === S.K_STAIR, r = t[o + (stair ? S.S_DIR : S.U_ROT)] * RAD, fx = Math.cos(r), fy = Math.sin(r), u = (stair ? t[o + S.S_RUN] : t[o + S.U_D]) / 2 + grow, n = (stair ? t[o + S.S_WIDTH] : t[o + S.U_W]) / 2 + grow;
  const x = t[o + S.X0] + (stair ? fx * t[o + S.S_RUN] / 2 : 0), y = t[o + S.Y0] + (stair ? fy * t[o + S.S_RUN] / 2 : 0); return [[1, 1], [-1, 1], [-1, -1], [1, -1]].map(([a, b]) => ({ x: x + fx * u * a - fy * n * b, y: y + fy * u * a + fx * n * b }));
}
/// The hole of an opening in its wall.
export function openingPoly(t, o, grow = 0) {
  const w = wallOf(t, HBStore.Find(t, t[o + S.O_WALL])), a = t[o + S.O_OFFSET] - grow, b = t[o + S.O_OFFSET] + t[o + S.O_WIDTH] + grow, h = w.half + grow;
  return [[a, h], [a, -h], [b, -h], [b, h]].map(([s, n]) => ({ x: w.x0 + w.ux * s - w.uy * n, y: w.y0 + w.uy * s + w.ux * n }));
}

/// Core's fills in the colours of the plan.
const corePen = (look, width) => ({ width, font: look.font, colours: { line: look.line, thin: look.thin, text: look.dim, body: look.fill, soft: look.shade, dark: look.line, water: mix(look.cold, look.fill, 0.24), glass: mix(look.glass, look.fill, 0.35), wood: mix('#b98b56', look.fill, 0.3), green: mix('#4e9a4b', look.fill, 0.42) } });
export function paint(c, v, t, level, look, o) {
  c.fillStyle = look.bg; c.fillRect(0, 0, v.width, v.height); c.lineJoin = 'miter';
  if (o.layers.grid && !o.paper) grid(c, v, t, look);
  const lw = Math.max(0.55, Math.min(1.25, v.scale * 14)), pen = { body: look.fill, dark: look.shade, line: look.line, thin: look.thin, width: lw, core: corePen(look, lw) };
  if (o.layers.below) below(c, v, t, level, look);
  floors(c, v, t, level, look, lw);
  if (o.overlay && !o.over) { c.save(); o.overlay(c, 'floor', []); c.restore(); }
  stairsFromBelow(c, v, t, level, look, lw); for (const s of records(t, S.K_STAIR, level)) stair(c, v, t, s, look, lw, false);
  if (o.layers.furniture) {
    const all = records(t, S.K_FURNITURE, level), rank = f => t[f + S.U_TYPE] === S.FU_RUG ? 0 : overhead(t[f + S.U_TYPE]) ? 2 : 1; all.sort((a, b) => rank(a) - rank(b) || t[a + S.U_H] - t[b + S.U_H]);
    for (const f of all) furniture(c, v, t, f, pen);
  }
  walls(c, v, t, level, look, o, lw); for (const p of records(t, S.K_OPENING, level)) opening(c, v, t, p, look, lw);
  if (!o.over) { if (o.layers.pipes) pipes(c, v, t, level, look); if (o.layers.wiring) wiring(c, v, t, level, look); }
  const names = o.layers.labels ? labels(c, v, t, level, look, o) : []; for (const l of names) label(c, l, look);
  if (o.overlay) { c.save(); o.overlay(c, 'top', names.map(l => [l.x - l.w / 2 - 3, l.y - l.h / 2 - 2, l.w + 6, l.h + 4])); c.restore(); }
  if (o.layers.dims && !o.overlay) dimensions(c, v, t, level, look, o); return names;
}

// ---------- ground ----------
/// A round step for lines at least px apart, following the grid of the house.
export function stepFor(scale, size, px) { for (let k = Math.max(1, size); ; k *= 10) for (const m of [1, 2, 5]) if (k * m * scale >= px) return k * m; }
function grid(c, v, t, look) {
  const size = t[S.GRID_SIZE], [x0, y1] = v.toWorld(0, 0), [x1, y0] = v.toWorld(v.width, v.height);
  if (t[S.GRID_KIND] === K.HBGrid.HEX) {
    const step = stepFor(v.scale, size, 16), h = step * Math.sqrt(3) / 2; c.strokeStyle = look['grid-strong']; c.lineWidth = 0.7; c.beginPath();
    for (let a = Math.ceil(y0 / h) * h; a <= y1; a += h) { const [px, py] = v.toScreen(x0, a), [qx] = v.toScreen(x1, a); c.moveTo(px, py); c.lineTo(qx, py); }
    for (const k of [1, -1]) { const s = k / Math.sqrt(3), lo = Math.min(x0 - y0 * s, x0 - y1 * s), hi = Math.max(x1 - y0 * s, x1 - y1 * s); for (let a = Math.ceil(lo / step) * step; a <= hi; a += step) { const [px, py] = v.toScreen(a + y0 * s, y0), [qx, qy] = v.toScreen(a + y1 * s, y1); c.moveTo(px, py); c.lineTo(qx, qy); } }
    c.stroke(); return;
  }
  for (const [px, color] of [[9, look.grid], [60, look['grid-strong']]]) {
    const step = stepFor(v.scale, size, px); c.strokeStyle = color; c.lineWidth = 1; c.beginPath();
    for (let x = Math.ceil(x0 / step) * step; x <= x1; x += step) { const p = Math.round(v.toScreen(x, 0)[0]) + 0.5; c.moveTo(p, 0); c.lineTo(p, v.height); }
    for (let y = Math.ceil(y0 / step) * step; y <= y1; y += step) { const p = Math.round(v.toScreen(0, y)[1]) + 0.5; c.moveTo(0, p); c.lineTo(v.width, p); }
    c.stroke();
  }
}
function below(c, v, t, level, look) {
  const under = HBGeom.LevelBelow(t, level); if (under < 0) return; const id = t[under];
  c.save(); c.globalAlpha = 0.32; c.beginPath(); for (const p of solids(t, id)) trace(c, v, p.poly); c.fillStyle = look.thin; c.fill();
  c.strokeStyle = look.thin; c.lineWidth = 0.8; c.setLineDash([4, 3]); for (const f of records(t, S.K_FURNITURE, id)) { c.beginPath(); trace(c, v, footprint(t, f)); c.stroke(); } c.restore();
}
function floors(c, v, t, level, look, lw) {
  const all = records(t, S.K_FLOOR, level), solid = all.filter(o => t[o + S.FL_TYPE] === S.FLOOR_SOLID), list = closed(t, level);
  if (solid.length) { c.beginPath(); for (const o of solid) trace(c, v, floorPoly(t, o)); c.lineWidth = lw * 2; c.strokeStyle = look.thin; c.stroke(); c.fillStyle = look.floor; c.fill(); }
  for (const r of list) {
    const use = r.use || r.guess, color = tint(use, look); c.beginPath(); trace(c, v, r.poly); for (const h of r.holes) trace(c, v, h); if (color) { c.fillStyle = color; c.fill('evenodd'); }
    const tile = use === S.USE_BATHROOM ? 300 : use === S.USE_KITCHEN || use === S.USE_UTILITY ? 450 : 0; if (!tile || tile * v.scale < 9) continue;
    c.save(); c.clip('evenodd'); const b = box(r.poly); c.strokeStyle = tint(use, look, look.dark ? 1.4 : 1.7); c.lineWidth = 0.8; c.beginPath();
    for (let x = b.x0 + tile; x < b.x1; x += tile) { const [px, py] = v.toScreen(x, b.y0), [, qy] = v.toScreen(x, b.y1); c.moveTo(px, py); c.lineTo(px, qy); }
    for (let y = b.y0 + tile; y < b.y1; y += tile) { const [px, py] = v.toScreen(b.x0, y), [qx] = v.toScreen(b.x1, y); c.moveTo(px, py); c.lineTo(qx, py); } c.stroke(); c.restore();
  }
  const stairs = holesOfStairs(t, level);
  for (const o of all) {
    if (t[o + S.FL_TYPE] !== S.FLOOR_VOID) continue; const poly = floorPoly(t, o), p = poly.map(q => v.toScreen(q.x, q.y)); c.beginPath(); trace(c, v, poly); c.fillStyle = look.bg; c.fill(); c.strokeStyle = look.line; c.lineWidth = lw; c.stroke();
    if (stairs.has(t[o])) continue; c.beginPath(); c.moveTo(...p[0]); c.lineTo(...p[2]); c.moveTo(...p[1]); c.lineTo(...p[3]); c.strokeStyle = look.thin; c.stroke(); // a cross is how plans show a hole
  }
}

// ---------- stairs ----------
/// Hole id -> offset of the stair that comes up through it.
export const holesOfStairs = (t, level) => cached(t, 'stairholes' + level, () => { const under = HBGeom.LevelBelow(t, level), m = new Map(); if (under >= 0) for (const o of records(t, S.K_STAIR, t[under])) { const h = HBRoom.HoleOf(t, o); if (h) m.set(h, o); } return m; });
function stairsFromBelow(c, v, t, level, look, lw) {
  for (const [hole, o] of holesOfStairs(t, level)) { c.save(); c.beginPath(); trace(c, v, floorPoly(t, HBStore.Find(t, hole))); c.clip(); stair(c, v, t, o, look, lw, true); c.restore(); }
}
function stair(c, v, t, o, look, lw, down) {
  const s = v.scale, run = t[o + S.S_RUN] * s, half = t[o + S.S_WIDTH] * s / 2, treads = t[o + S.S_STEPS] - 1, [x, y] = v.toScreen(t[o + S.X0], t[o + S.Y0]), cut = down ? run : run * 0.58, slope = half * 0.5;
  c.save(); c.translate(x, y); c.rotate(-t[o + S.S_DIR] * RAD); // from here x is the way up
  c.fillStyle = look.fill; c.fillRect(0, -half, run, half * 2); c.lineWidth = lw; c.strokeStyle = look.line;
  const part = (dash, clip) => { c.save(); c.beginPath(); clip(); c.clip(); c.setLineDash(dash); c.beginPath(); c.rect(0, -half, run, half * 2); for (let i = 1; i < treads; i++) { c.moveTo(run * i / treads, -half); c.lineTo(run * i / treads, half); } c.stroke(); c.restore(); };
  if (down) part([], () => c.rect(-9, -half - 9, run + 18, half * 2 + 18));
  else {
    part([], () => { c.moveTo(-9, -half - 9); c.lineTo(cut + slope, -half - 9); c.lineTo(cut - slope, half + 9); c.lineTo(-9, half + 9); c.closePath(); });
    c.globalAlpha = 0.55; part([4, 3], () => { c.moveTo(run + 9, -half - 9); c.lineTo(cut + slope, -half - 9); c.lineTo(cut - slope, half + 9); c.lineTo(run + 9, half + 9); c.closePath(); }); c.globalAlpha = 1;
    // where the plan is cut the stair breaks off, with a zigzag
    const z = Math.min(9, half * 0.2); c.lineWidth = lw * 1.4; c.beginPath(); c.moveTo(cut + slope, -half); c.lineTo(cut + slope * 0.18, -half * 0.18); c.lineTo(cut + z, z * 0.2); c.lineTo(cut - z, -z * 0.2); c.lineTo(cut - slope * 0.18, half * 0.18); c.lineTo(cut - slope, half); c.stroke();
  }
  const size = Math.max(8, Math.min(12, half * 0.45)), a = down ? run - run / treads * 0.5 : run / treads * 0.5, b = down ? Math.max(run * 0.25, run / treads) : cut - slope * 0.3 - 6, back = down ? 1 : -1;
  c.font = `600 ${size}px ${look.font}`; const w = c.measureText(down ? 'DN' : 'UP').width;
  c.strokeStyle = c.fillStyle = look.text; c.lineWidth = lw * 1.2; c.beginPath(); c.arc(a, 0, 2.2, 0, 7); c.fill(); c.beginPath(); c.moveTo(a, 0); c.lineTo(b, 0); c.stroke();
  c.beginPath(); c.moveTo(b, 0); c.lineTo(b + back * 8, -3.6); c.lineTo(b + back * 8, 3.6); c.closePath(); c.fill();
  if (Math.abs(b - a) > w + 26 && half > 9) { const m = a + (b - a) * 0.42; c.translate(m, 0); const turn = t[o + S.S_DIR] % 360; if (turn > 90 && turn <= 270) c.rotate(Math.PI); c.fillStyle = look.fill; c.fillRect(-w / 2 - 3, -size * 0.6, w + 6, size * 1.2); c.fillStyle = look.text; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText(down ? 'DN' : 'UP', 0, 0.5); }
  c.restore();
}

// ---------- furniture ----------
export function furniture(c, v, t, o, pen) {
  const [x, y] = v.toScreen(t[o + S.X0], t[o + S.Y0]), type = t[o + S.U_TYPE], w = t[o + S.U_W], d = t[o + S.U_D], r = Math.hypot(w, d) / 2 * v.scale; if (x + r < 0 || y + r < 0 || x - r > v.width || y - r > v.height) return;
  if (pen.core) { c.save(); if (type === S.FU_RUG) c.globalAlpha = 0.75; const done = drawRecord(c, v, t, o, pen.core); c.restore(); if (done) return; }
  c.save(); c.translate(x, y); c.rotate(-t[o + S.U_ROT] * RAD - Math.PI / 2); c.lineJoin = 'round'; if (overhead(type)) c.setLineDash([5, 3]); if (type === S.FU_RUG) c.globalAlpha = 0.75;
  paintSymbol(c, symbol(type, t[o + S.U_STYLE], w, d), v.scale, pen); c.restore();
}

// ---------- walls and what is in them ----------
function walls(c, v, t, level, look, o, lw) {
  const parts = solids(t, level); c.lineJoin = 'round';
  // the outline goes under the fill, twice as wide: only the half outside the wall is left, so joints show no line
  for (const outer of [false, true]) { c.beginPath(); for (const p of parts) if (p.outer === outer) trace(c, v, p.poly); c.strokeStyle = look.wall; c.lineWidth = outer ? Math.max(1.6, lw * 2.4) : Math.max(1, lw * 1.2); c.stroke(); }
  c.beginPath(); for (const p of parts) trace(c, v, area(p.poly) < 0 ? p.poly.slice().reverse() : p.poly); c.fillStyle = look.wall; c.fill();
}
const area = p => { let a = 0; for (let i = 0, j = p.length - 1; i < p.length; j = i++) a += p[j].x * p[i].y - p[i].x * p[j].y; return a; };
const swings = type => type === S.OP_DOOR || type === S.OP_ENTRY || type === S.OP_BACKDOOR;
function opening(c, v, t, o, look, lw) {
  { const w = wallOf(t, HBStore.Find(t, t[o + S.O_WALL])), a = t[o + S.O_OFFSET], b = a + t[o + S.O_WIDTH], h = w.half, q = [[a, h], [b, h], [b, -h], [a, -h]].map(([s, n]) => v.toScreen(w.x0 + w.ux * s - w.uy * n, w.y0 + w.uy * s + w.ux * n)); c.fillStyle = look.bg; c.beginPath(); q.forEach((p, i) => i ? c.lineTo(...p) : c.moveTo(...p)); c.closePath(); if (t[o + S.O_TYPE] === S.OP_WINDOW) c.fill(); if (drawRecord(c, v, t, o, corePen(look, lw))) return; }
  const w = wallOf(t, HBStore.Find(t, t[o + S.O_WALL])), s = v.scale, [x, y] = v.toScreen(w.x0 + w.ux * t[o + S.O_OFFSET], w.y0 + w.uy * t[o + S.O_OFFSET]), wide = t[o + S.O_WIDTH] * s, h = w.half * s, type = t[o + S.O_TYPE], style = HBCatalog.OpeningStyleName(type, t[o + S.O_STYLE]).toLowerCase();
  c.save(); c.translate(x, y); c.rotate(Math.atan2(-w.uy, w.ux)); // x runs along the wall, -y is its left
  c.lineWidth = lw; c.strokeStyle = look.line; c.lineCap = 'butt'; const line = (...p) => { c.beginPath(); for (let i = 0; i < p.length; i += 4) { c.moveTo(p[i], p[i + 1]); c.lineTo(p[i + 2], p[i + 3]); } c.stroke(); };
  if (type === S.OP_WINDOW) {
    c.fillStyle = look.bg; c.fillRect(0, -h, wide, h * 2); line(0, -h, wide, -h, 0, h, wide, h); c.fillStyle = fade(look.glass, 0.28); const g = Math.max(1.2, h * 0.3); c.strokeStyle = look.glass; c.lineWidth = lw * 1.1;
    if (/slid|glid/.test(style)) { c.strokeRect(0, -g, wide * 0.53, g); c.strokeRect(wide * 0.47, 0, wide * 0.53, g); } else { c.fillRect(0, -g, wide, g * 2); line(0, -g, wide, -g, 0, g, wide, g); if (/case|double|french/.test(style)) line(wide / 2, -g, wide / 2, g); }
  } else if (swings(type)) {
    if (type !== S.OP_DOOR) { c.strokeStyle = look.thin; line(0, -h, wide, -h, 0, h, wide, h); } c.strokeStyle = look.line; const leaf = Math.max(1.6, 38 * s);
    const one = (hinge, len, side) => { // side -1: to the left of the wall. Hung on the face it swings to
      const dir = hinge ? -1 : 1, x0 = hinge ? wide : 0; c.save(); c.translate(x0, side * h); c.scale(dir, side); c.strokeStyle = look.thin; c.lineWidth = lw * 0.9; c.beginPath(); c.arc(0, 0, len, 0, Math.PI / 2); c.stroke();
      c.fillStyle = look.fill; c.strokeStyle = look.line; c.lineWidth = lw; c.beginPath(); c.rect(0, 0, leaf, len); c.fill(); c.stroke(); c.restore();
    };
    const hinge = t[o + S.O_HINGE], side = hinge & 2 ? 1 : -1, end = hinge & 1;
    if (/pocket|barn/.test(style)) { const y = /barn/.test(style) ? side * (h + leaf) : 0; c.fillStyle = look.fill; c.beginPath(); c.rect(end ? wide * 0.35 : -wide * 0.35, y - leaf / 2, wide, leaf); c.fill(); c.stroke(); }
    else if (/slid|glid|patio/.test(style)) { c.fillStyle = look.fill; for (const [a, b] of [[0, -leaf], [wide * 0.47, 0]]) { c.beginPath(); c.rect(a, b, wide * 0.53, leaf); c.fill(); c.stroke(); } }
    else if (/fold/.test(style)) { c.beginPath(); const x0 = end ? wide : 0, k = end ? -1 : 1, q = wide * 0.24; c.moveTo(x0, 0); for (let i = 1; i < 5; i++) c.lineTo(x0 + k * i * q * 0.35, i % 2 ? side * (h + q) : side * h * 0.4); c.lineWidth = lw * 1.6; c.stroke(); }
    else if (/garage|overhead|roll/.test(style)) { c.setLineDash([6, 4]); c.strokeRect(0, side < 0 ? -h - wide * 0.8 : h, wide, wide * 0.8); c.setLineDash([]); line(0, 0, wide, 0); }
    else if (/double|french/.test(style)) { one(0, wide / 2, side); one(1, wide / 2, side); } else one(end, wide, side);
  } else { c.setLineDash([5, 4]); c.strokeStyle = look.thin; line(0, -h, wide, -h, 0, h, wide, h); }
  c.restore();
}

// ---------- wiring and pipes ----------
function pipes(c, v, t, level, look) {
  const color = [look.cold, look.hot, look.drain, look.vent]; c.save(); c.lineCap = 'round';
  for (const o of records(t, S.K_PLUMBING, level).sort((a, b) => t[b + S.R_TYPE] - t[a + S.R_TYPE])) {
    const a = v.toScreen(t[o + S.X0], t[o + S.Y0]), b = v.toScreen(t[o + S.R_X1], t[o + S.R_Y1]), type = t[o + S.R_TYPE], w = Math.max(1.3, Math.min(5, t[o + S.R_SIZE] * v.scale)); c.strokeStyle = c.fillStyle = color[type]; c.lineWidth = w; c.setLineDash(type === S.PL_VENT ? [6, 4] : type === S.PL_DRAIN ? [10, 3] : []);
    c.beginPath(); if (Math.hypot(a[0] - b[0], a[1] - b[1]) < 1) { c.setLineDash([]); c.arc(a[0], a[1], w * 0.5 + 1.6, 0, 7); c.fillStyle = look.bg; c.fill(); c.lineWidth = 1.3; } else { c.moveTo(...a); c.lineTo(...b); } c.stroke();
  }
  c.restore();
}
function wiring(c, v, t, level, look) {
  c.save(); const all = records(t, S.K_ELECTRICAL, level); c.strokeStyle = look.wire; c.lineWidth = 1.1; c.beginPath();
  for (const o of all) if (t[o + S.R_TYPE] === S.EL_CABLE) { c.moveTo(...v.toScreen(t[o + S.X0], t[o + S.Y0])); c.lineTo(...v.toScreen(t[o + S.R_X1], t[o + S.R_Y1])); } c.stroke();
  for (const o of all) if (t[o + S.R_TYPE] !== S.EL_CABLE) device(c, v, t, o, look); c.restore();
}
/// Where the mark of a device goes: outlets and switches a little into the room, off the face of their wall.
export function devicePlace(t, o, scale) {
  const x = t[o + S.X0], y = t[o + S.Y0], dx = x - t[o + S.R_X1], dy = y - t[o + S.R_Y1], l = Math.hypot(dx, dy), type = t[o + S.R_TYPE]; if (type === S.EL_LIGHT || l < 1) return { x, y, nx: 0, ny: 1 }; const out = (type === S.EL_PANEL ? 4 : 8) / scale; return { x: x + dx / l * out, y: y + dy / l * out, nx: dx / l, ny: dy / l };
}
function device(c, v, t, o, look) {
  const p = devicePlace(t, o, v.scale), [x, y] = v.toScreen(p.x, p.y), type = t[o + S.R_TYPE]; c.save(); c.translate(x, y); c.lineWidth = 1.3; c.strokeStyle = look.wire; c.fillStyle = look.bg;
  if (type === S.EL_LIGHT) { const r = Math.max(6, Math.min(12, 110 * v.scale)); c.beginPath(); c.arc(0, 0, r, 0, 7); c.fill(); c.stroke(); c.beginPath(); for (const a of [0.785, 2.356]) { c.moveTo(-r * Math.cos(a), -r * Math.sin(a)); c.lineTo(r * Math.cos(a), r * Math.sin(a)); } c.stroke(); }
  else {
    c.rotate(Math.atan2(-p.ny, p.nx) + Math.PI / 2);
    if (type === S.EL_OUTLET) { c.beginPath(); c.arc(0, 0, 5.2, 0, 7); c.fill(); c.stroke(); c.beginPath(); c.moveTo(-1.8, 7.5); c.lineTo(-1.8, -3); c.moveTo(1.8, 7.5); c.lineTo(1.8, -3); c.stroke(); }
    else if (type === S.EL_SWITCH) { c.beginPath(); c.arc(0, 2, 3, 0, 7); c.fillStyle = look.wire; c.fill(); c.beginPath(); c.moveTo(0, 2); c.lineTo(5, -7); c.lineTo(8.5, -5); c.stroke(); }
    else { const w = Math.max(12, 380 * v.scale); c.beginPath(); c.rect(-w / 2, -4, w, 8); c.fill(); c.stroke(); c.beginPath(); c.moveTo(-w / 2, 4); c.lineTo(w / 2, 4); c.lineTo(w / 2, -4); c.closePath(); c.fillStyle = look.wire; c.fill(); }
  }
  c.restore();
}

// ---------- names of rooms ----------
/// Where each name goes and what it says: [{ x, y, w, h (screen, from its middle), lines, tagId, room }]. Keeps clear of furniture where it can.
export function labels(c, v, t, level, look, o) {
  const out = [], things = o.layers.furniture ? records(t, S.K_FURNITURE, level).filter(f => t[f + S.U_TYPE] !== S.FU_RUG).concat(records(t, S.K_STAIR, level)).map(f => box(footprint(t, f))) : []; for (const f of records(t, S.K_FLOOR, level)) if (t[f + S.FL_TYPE] === S.FLOOR_VOID) things.push(box(floorPoly(t, f)));
  for (const d of records(t, S.K_OPENING, level)) if (t[d + S.O_TYPE] <= S.OP_BACKDOOR) { const q = openingPoly(t, d), w = wallOf(t, HBStore.Find(t, t[d + S.O_WALL])), k = (t[d + S.O_HINGE] & 2 ? -1 : 1) * t[d + S.O_WIDTH] * 0.8; things.push(box([...q, ...q.map(e => ({ x: e.x - w.uy * k, y: e.y + w.ux * k }))])); } // where a door swings
  if (o.layers.wiring) for (const e of records(t, S.K_ELECTRICAL, level)) if (t[e + S.R_TYPE] === S.EL_LIGHT) things.push({ x0: t[e + S.X0] - 120, x1: t[e + S.X0] + 120, y0: t[e + S.Y0] - 120, y1: t[e + S.Y0] + 120 });
  for (const r of closed(t, level)) {
    const b = box(r.poly), wide = (b.x1 - b.x0) * v.scale, high = (b.y1 - b.y0) * v.scale, use = r.use || r.guess, big = Math.max(10.5, Math.min(14, Math.sqrt(r.area) * v.scale * 0.052)), size = r.area > (b.x1 - b.x0) * (b.y1 - b.y0) * 0.97 ? `${fmt(b.x1 - b.x0, o.units, false)} \u00D7 ${fmt(b.y1 - b.y0, o.units, false)}` : '';
    if (o.overlay && !use) continue; // an analysis has its own words to put there
    let lines = [use ? { text: USE_NAMES[use].toUpperCase(), font: `600 ${big.toFixed(1)}px ${look.font}`, h: big * 1.4, sure: !!r.use } : null, size && { text: size, font: `400 ${(big * 0.84).toFixed(1)}px ${look.font}`, h: big * 1.15, soft: true }, { text: fmtArea(r.area, o.units), font: `400 ${(big * 0.84).toFixed(1)}px ${look.font}`, h: big * 1.15, soft: true }].filter(Boolean).slice(0, o.overlay ? 1 : 3);
    const measure = () => { let w = 0, h = 0; for (const l of lines) { c.font = l.font; w = Math.max(w, c.measureText(l.text).width); h += l.h; } return [w, h]; };
    let [w, h] = measure(); while (lines.length > 1 && (w > wide - 6 || h > high * 0.75)) { lines.splice(lines.length > 2 || !use ? lines.length - 2 : 1, 1); [w, h] = measure(); } if (w > wide - 2 || h > high - 2) continue;
    const p = spot(t, level, r, b, things, w / v.scale, h / v.scale, `${Math.round(Math.log2(v.scale) * 4)} ${Math.round(w / 10)} ${lines.length}` + (o.layers.furniture ? 'f' : '') + (o.layers.wiring ? 'w' : '') + (o.overlay ? 'o' : '')), [x, y] = v.toScreen(p.x, p.y); out.push({ x, y, w, h, lines, tagId: r.tagId, room: r });
  }
  return out;
}
const spot = (t, level, r, b, things, w, h, key) => cached(t, `label ${level} ${r.x} ${r.y} ${key}`, () => {
  const polys = [r.poly, ...r.holes], near = things.filter(q => q.x1 > b.x0 && q.x0 < b.x1 && q.y1 > b.y0 && q.y0 < b.y1); let best = { x: r.x, y: r.y, cost: Infinity }; const size = Math.max(b.x1 - b.x0, b.y1 - b.y0);
  for (let i = 0; i <= 24; i++) for (let j = 0; j <= 24; j++) {
    const x = i ? b.x0 + (b.x1 - b.x0) * i / 25 : r.x, y = j ? b.y0 + (b.y1 - b.y0) * j / 25 : r.y; let cost = Math.hypot(x - r.x, y - r.y) / size; if (cost >= best.cost) continue;
    for (const q of near) cost += 4 * Math.max(0, Math.min(q.x1, x + w * 0.6) - Math.max(q.x0, x - w * 0.6)) * Math.max(0, Math.min(q.y1, y + h * 0.55) - Math.max(q.y0, y - h * 0.55)) / (w * h);
    if (cost >= best.cost) continue; for (const [k, l] of [[-0.54, -0.5], [0.54, -0.5], [0.54, 0.5], [-0.54, 0.5]]) if (depth(polys, x + w * k, y + h * l) < 0) cost += 3; if (cost < best.cost) best = { x, y, cost };
  }
  return best;
});
function label(c, l, look) {
  let y = l.y - l.h / 2; c.save(); c.textAlign = 'center'; c.textBaseline = 'middle'; c.lineJoin = 'round';
  for (const q of l.lines) { c.font = q.font; y += q.h / 2; c.strokeStyle = look.floor; c.lineWidth = 3; c.globalAlpha = 0.85; c.strokeText(q.text, l.x, y); c.globalAlpha = 1; c.fillStyle = q.soft ? look.dim : look.text; c.fillText(q.text, l.x, y); y += q.h / 2; } c.restore();
}

// ---------- dimensions round the house ----------
export const TIER = 23;
function dimensions(c, v, t, level, look, o) {
  const { sides, slanted } = strings(t, level), dx = [0, 1, 0, -1], dy = [-1, 0, 1, 0];
  for (const { side, at, tiers, away } of sides) tiers.forEach((l, i) => {
    const flat = side % 2 === 0, off = 16 + i * TIER + (away ? 30 : 0), sx = dx[side] * off, sy = -dy[side] * off;
    for (let k = 1; k < l.length; k++) {
      let a = flat ? v.toScreen(l[k - 1], at) : v.toScreen(at, l[k - 1]), b = flat ? v.toScreen(l[k], at) : v.toScreen(at, l[k]); a = [a[0] + sx, a[1] + sy]; b = [b[0] + sx, b[1] + sy];
      c.strokeStyle = look.dim; c.lineWidth = 0.6; c.globalAlpha = 0.6; c.beginPath(); for (const p of k === 1 ? [a, b] : [b]) { c.moveTo(p[0] - dx[side] * (i ? TIER - 6 : off - 6), p[1] + dy[side] * (i ? TIER - 6 : off - 6)); c.lineTo(p[0] + dx[side] * 5, p[1] - dy[side] * 5); } c.stroke(); c.globalAlpha = 1;
      dimLine(c, look, ...a, ...b, fmt(l[k] - l[k - 1], o.units), { tight: true });
    }
  });
  for (const [ax, ay, bx, by] of slanted) dimLine(c, look, ...v.toScreen(ax, ay), ...v.toScreen(bx, by), fmt(Math.hypot(bx - ax, by - ay), o.units), { off: 20, reach: true, tight: true });
}

// ---------- north, scale ----------
export function northArrow(c, look, x, y, r, deg) {
  c.save(); c.translate(x, y); c.lineWidth = 1; c.strokeStyle = look.dim; c.fillStyle = fade(look.bg, 0.85); c.beginPath(); c.arc(0, 0, r, 0, 7); c.fill(); c.stroke(); c.rotate(-deg * RAD);
  c.fillStyle = look.text; c.beginPath(); c.moveTo(0, -r * 0.78); c.lineTo(r * 0.34, r * 0.5); c.lineTo(0, r * 0.22); c.closePath(); c.fill(); c.strokeStyle = look.text; c.beginPath(); c.moveTo(0, -r * 0.78); c.lineTo(-r * 0.34, r * 0.5); c.lineTo(0, r * 0.22); c.closePath(); c.stroke();
  c.translate(0, -r - 8); c.rotate(deg * RAD); c.font = `600 11px ${look.font}`; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('N', 0, 0); c.restore();
}
/// A bar of a round length, its left end at x, or its right end.
export function scaleBar(c, look, x, y, scale, units, max = 150, right = false) {
  const unit = units === 'm' ? 1000 : 304.8, n = [100, 50, 20, 10, 5, 2, 1, 0.5, 0.2, 0.1].find(n => n * unit * scale <= max) ?? 0.1, w = n * unit * scale, text = units === 'm' ? (n < 1 ? `${n * 100} cm` : `${n} m`) : n < 1 ? fmt(n * unit, units) : `${n} ft`;
  if (right) x -= w; c.save(); c.lineWidth = 1; c.strokeStyle = c.fillStyle = look.dim; for (let i = 0; i < 4; i++) i % 2 ? c.strokeRect(x + w * i / 4, y - 4, w / 4, 4) : (c.fillRect(x + w * i / 4, y - 4, w / 4, 4), c.strokeRect(x + w * i / 4, y - 4, w / 4, 4));
  c.font = `500 11px ${look.font}`; c.textBaseline = 'alphabetic'; c.textAlign = 'center'; c.fillText('0', x, y - 8); c.fillText(text, x + w, y - 8); c.restore();
}
export function rulers(c, v, look, units, mark) {
  const band = 18, unit = units === 'm' ? 1000 : 304.8, big = [0.1, 0.2, 0.5, 1, 2, 5, 10, 20, 50, 100].find(n => n * unit * v.scale >= 56) ?? 100, step = big * unit, parts = units === 'm' ? 5 : big >= 5 ? 5 : big >= 2 ? 2 : 4; c.save();
  c.fillStyle = look.bg; c.fillRect(0, 0, v.width, band); c.fillRect(0, 0, band, v.height); c.strokeStyle = look['grid-strong']; c.lineWidth = 1; c.beginPath(); c.moveTo(band, band + 0.5); c.lineTo(v.width, band + 0.5); c.moveTo(band + 0.5, band); c.lineTo(band + 0.5, v.height); c.stroke();
  c.font = `400 10px ${look.font}`; c.fillStyle = look.dim; c.strokeStyle = look.thin; c.textAlign = 'left'; c.textBaseline = 'middle'; const say = n => `${+n.toFixed(2)}`, [x0, y1] = v.toWorld(band, band), [x1, y0] = v.toWorld(v.width, v.height); c.beginPath();
  for (let i = Math.floor(x0 / step * parts); i <= x1 / step * parts; i++) { const x = Math.round(v.toScreen(i * step / parts, 0)[0]) + 0.5, on = i % parts === 0; if (x < band) continue; c.moveTo(x, band); c.lineTo(x, on ? 3 : band - 4); if (on) c.fillText(say(i / parts * big), x + 3, 8); }
  for (let i = Math.floor(y0 / step * parts); i <= y1 / step * parts; i++) { const y = Math.round(v.toScreen(0, i * step / parts)[1]) + 0.5, on = i % parts === 0; if (y < band) continue; c.moveTo(band, y); c.lineTo(on ? 3 : band - 4, y); if (on) { c.save(); c.translate(8, y - 3); c.rotate(-Math.PI / 2); c.fillText(say(i / parts * big), 0, 0); c.restore(); } } c.stroke();
  if (mark) { c.strokeStyle = look.accent; c.beginPath(); c.moveTo(mark[0], 0); c.lineTo(mark[0], band); c.moveTo(0, mark[1]); c.lineTo(band, mark[1]); c.stroke(); }
  c.fillStyle = look.bg; c.fillRect(0, 0, band, band); c.font = `500 9px ${look.font}`; c.textAlign = 'center'; c.fillStyle = look.dim; c.fillText(units === 'm' ? 'm' : 'ft', 9, 9); c.restore();
}
