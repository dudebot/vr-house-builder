// Air and warmth over the plan: where air comes in, moves and leaves, which rooms are cold, stuffy or draughty.
// The physics is Core/HBDraft.cs and HBDraftAir.cs; here are only the weather controls, the drawing and the words around it.
import * as K from '../../kernel.js';
import { store, on, emit, rec, select, goLevel, setHouse } from '../store.js';
const { HBDraft: H, HBDraftAir: A, HBSchema: S, HBStore } = K;

// ---------- what the user chose; it stays while the page is open ----------
const PRESETS = [
  ['winter', 'Winter night', s => H.Winter(s)],
  ['windy', 'Windy autumn day', s => { H.Winter(s); s[H.S_OUT] = 80; s[H.S_WIND] = 110; s[H.S_FROM] = 250; s[H.S_MONTH] = 11; s[H.S_HOUR] = 14; }],
  ['breeze', 'Summer night, windows open', s => H.SummerNight(s)],
  ['hot', 'Hot afternoon', s => { H.SummerNight(s); s[H.S_OUT] = 330; s[H.S_HOUR] = 16; s[H.S_SUN] = 90; s[H.S_WINDOWS] = 0; s[H.S_WIND] = 20; }],
];
const S0 = H.NewSettings(), ui = { preset: 'winter', show: 'warm', air: true, focus: 0, open: false };
const spare = []; let current = null, changes = 0; // buffers not in use; the result on screen; how often a control was moved

const link = (r, k) => { const o = H.LI + k * H.LI_ROW, q = H.LD + k * H.LD_ROW, m = r.m, d = r.d; return { kind: m[o], id: m[o + 1], a: m[o + 2], b: m[o + 3], open: m[o + 4] === 1, x: m[o + 5], y: m[o + 6], level: m[o + 7], area: d[q], w: d[q + H.L_W] * 1000, nx: d[q + H.L_NX], ny: d[q + H.L_NY], ab: d[q + H.L_AB], ba: d[q + H.L_BA], speed: d[q + H.L_SPEED] }; };
const zone = (r, z) => { const o = H.ZI + z * H.ZI_ROW, q = H.ZD + z * H.ZD_ROW, m = r.m, d = r.d; return { z, level: m[o], use: m[o + 1], cells: m[o + 2], heated: m[o + 4] === 1, bed: m[o + 7], area: d[q], x: d[q + H.Z_X], y: d[q + H.Z_Y], t: d[q + H.Z_T], heat: d[q + H.Z_HEATING], loss: d[q + H.Z_FABRIC] + d[q + H.Z_VENT], fresh: d[q + H.Z_FRESH], ach: d[q + H.Z_ACH], volume: d[q + H.Z_SPACE] * d[q + H.Z_HEIGHT], co2: d[q + H.Z_CO2], airing: d[q + H.Z_AIRING], people: d[q + H.Z_PEOPLE], dr: d[q + H.Z_DR] }; };

// ---------- working it out ----------
async function compute(tick) {
  // worked on apart from the result on screen, so a run that is given up leaves that alone; two runs may overlap for a moment
  const b = spare.pop() ?? { m: H.NewInts(), d: H.NewDoubles(), c: H.NewCells(), f: A.NewDoubles(), found: A.NewFound() }; try { return await work(b, tick); } finally { spare.push(b); }
}
async function work({ m, d, c, f, found }, tick) {
  const t = store.table, s = S0.slice(); let at = performance.now(), ms = 0;
  H.Begin(t, s, m, d);
  while (H.Step(t, s, m, d, c, f, found, 6000) !== H.DONE) {
    const now = performance.now(); if (now - at < 12) continue;
    ms += now - at; if (tick && await tick() === false) return null; at = performance.now();
  }
  const r = { m: m.slice(), d: d.slice(), c: c.slice(0, H.MAX_CELLS), bits: c.slice(H.C_BITS, H.C_BITS + H.MAX_CELLS), f: f.slice(0, H.MAX_CELLS * 5), s, version: store.version, north: t[S.NORTH], ms: ms + performance.now() - at };
  r.zones = Array.from({ length: Math.max(0, m[H.M_ZONES] - 1) }, (_, i) => zone(r, i + 1)); r.links = Array.from({ length: m[H.M_LINKS] }, (_, k) => link(r, k));
  r.levels = Array.from({ length: m[H.M_LEVELS] }, (_, i) => m[H.LV + i * H.LV_ROW]);
  const n = {}; for (const z of r.zones) { const w = H.UseName(z.use); n[w] = (n[w] ?? 0) + 1; z.name = w; z.nth = n[w]; } for (const z of r.zones) if (n[z.name] > 1) z.name += ' ' + z.nth;
  r.findings = Array.from({ length: m[H.M_FOUND] }, (_, i) => { const o = i * A.FSTRIDE; return { rule: found[o], sev: found[o + 1], id: found[o + 2], other: found[o + 3], zone: found[o + 4], value: found[o + 5] / 10, value2: found[o + 6] / 10, level: found[o + 7] }; });
  r.most = Math.max(1, ...r.links.filter(l => l.kind <= 4 || l.kind === H.L_HOLE).map(l => Math.max(l.ab, l.ba))); r.pictures = new Map(); r.lines = new Map(); r.inlets = null;
  return r;
}
// A control was moved: the house is the same, so nobody else has to know. The result on screen is filled anew in place.
let again = 0;
async function rerun(refresh) {
  changes++; const mine = ++again, into = current, r = await compute(async () => { await new Promise(f => setTimeout(f)); return mine === again; });
  if (!r || mine !== again || into !== current || !into) return; Object.assign(into, r); refresh(); emit('view');
}

// ---------- words and units ----------
const us = () => store.units === 'ft', num = (v, n = 0) => v.toFixed(n).replace(/^-0(\.0+)?$/, '0$1').replace(/\B(?=(\d{3})+$)/g, n ? '' : ',');
const say = {
  temp: (c, n = us() ? 0 : 1) => num(us() ? c * 1.8 + 32 : c, n) + '°', full: c => say.temp(c, 0) + (us() ? 'F' : 'C'),
  flow: q => us() ? num(q * 0.5886) + ' cfm' : num(q) + ' m³/h', power: w => us() ? num(Math.round(w * 0.03412) * 100) + ' BTU/h' : w >= 950 ? num(w / 1000, 1) + ' kW' : num(Math.round(w / 10) * 10) + ' W',
  wind: v => us() ? num(v * 2.237) + ' mph' : num(v, 1) + ' m/s', speed: v => us() ? num(v * 196.85) + ' ft/min' : num(v, 2) + ' m/s', area: a => us() ? num(a * 10.764) + ' ft²' : num(a, 0) + ' m²',
};
const POINTS = ['north', 'north-east', 'east', 'south-east', 'south', 'south-west', 'west', 'north-west'], point = deg => POINTS[Math.round(deg / 45) % 8];
const MONTHS = 'January,February,March,April,May,June,July,August,September,October,November,December'.split(',');
const PIECES = { [S.FU_SOFA]: 'Sofa', [S.FU_SECTIONAL]: 'Corner sofa', [S.FU_ARMCHAIR]: 'Armchair', [S.FU_DESK]: 'Desk', [S.FU_TABLE]: 'Table', [S.FU_OFFICE_CHAIR]: 'Desk chair' };
function valueText(x) {
  switch (A.Unit(x.rule)) {
    case 1: return `${num(x.value)} in 100 people would complain`;
    case 2: return x.rule === A.COLD_ROOM ? `${say.full(x.value)} instead of ${say.full(x.value2)}` : say.full(x.value);
    case 3: return x.rule === A.LEAKY ? `${num(x.value, 1)} air changes an hour in a blower door test; new houses have 3 or fewer` : `${num(x.value)} air changes an hour with a breeze`;
    case 4: return `About ${num(Math.round(x.value / 100) * 100)} ppm CO₂ after 8 hours, ${num(x.value2, 2)} air changes an hour`;
    case 5: return say.flow(x.value) + (x.rule === A.STAIR_CHIMNEY ? ' rise through it' : ' come down');
    case 6: return say.area(x.value) + (x.rule === A.ENTRY_LIVING ? ' behind it' : '');
    case 7: return `${say.speed(x.value)} at its foot`;
    case 8: return `${num(x.value)} Pa below outdoors with the fans on`;
    default: return '';
  }
}

// ---------- colours ----------
const mix = (a, b, t) => a.map((v, i) => v + (b[i] - v) * t);
function ramp(stops, v) { if (v <= stops[0][0]) return stops[0][1]; for (let i = 1; i < stops.length; i++) if (v <= stops[i][0]) return mix(stops[i - 1][1], stops[i][1], (v - stops[i - 1][0]) / (stops[i][0] - stops[i - 1][0])); return stops.at(-1)[1]; }
// r, g, b, opacity. Warmth runs from blue over near white (dark: near nothing) to red; draught and speed from nothing to dark.
const WARM = { light: [[0, [28, 78, 158, 235]], [10, [64, 126, 200, 225]], [16, [140, 188, 230, 205]], [20, [240, 238, 226, 170]], [23, [250, 214, 150, 200]], [27, [238, 146, 78, 220]], [33, [196, 58, 44, 235]]], dark: [[0, [40, 96, 200, 200]], [10, [50, 118, 206, 170]], [16, [70, 140, 200, 120]], [20, [150, 150, 130, 50]], [23, [214, 158, 70, 100]], [27, [228, 120, 50, 150]], [33, [222, 66, 50, 190]]] };
const DRAUGHT = { light: [[4, [120, 190, 235, 0]], [12, [120, 190, 235, 120]], [20, [70, 120, 225, 190]], [35, [105, 45, 190, 220]], [60, [80, 10, 120, 235]]], dark: [[4, [90, 170, 230, 0]], [12, [90, 170, 230, 85]], [20, [90, 135, 250, 150]], [35, [160, 95, 250, 195]], [60, [235, 120, 250, 220]]] };
const SPEED = { light: [[0.02, [90, 190, 185, 0]], [0.1, [90, 190, 185, 110]], [0.3, [20, 140, 150, 180]], [0.8, [10, 80, 110, 225]]], dark: [[0.02, [70, 190, 180, 0]], [0.1, [70, 190, 180, 80]], [0.3, [70, 205, 195, 145]], [0.8, [170, 245, 225, 205]]] };
const MAPS = { warm: WARM, draught: DRAUGHT, speed: SPEED };
const css = (c, a = 1) => `rgba(${c[0] | 0},${c[1] | 0},${c[2] | 0},${a})`;
/// The page may set its own theme, so the background behind the element decides, not the system.
export function isDark(el) {
  for (let e = el; e; e = e.parentElement) { const c = getComputedStyle(e).backgroundColor.match(/[\d.]+/g)?.map(Number); if (c && c.length >= 3 && (c[3] ?? 1) > 0.5) return c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11 < 118; }
  return matchMedia('(prefers-color-scheme: dark)').matches;
}
const calmMotion = () => matchMedia('(prefers-reduced-motion: reduce)').matches;

// ---------- the coloured floor: one small picture per storey, four points to a cell, kept until the numbers change ----------
const FINE = 4;
function picture(r, li, show, dark) {
  const key = `${li} ${show} ${dark}`; if (r.pictures.has(key)) return r.pictures.get(key);
  const nx = r.m[H.M_NX], ny = r.m[H.M_NY], base = li * nx * ny, stops = MAPS[show][dark ? 'dark' : 'light'], part = show === 'warm' ? A.F_COLD : show === 'draught' ? A.F_DR : A.F_SPEED;
  const cv = document.createElement('canvas'); cv.width = nx * FINE; cv.height = ny * FINE; const g = cv.getContext('2d'), img = g.createImageData(cv.width, cv.height), value = i => show === 'warm' ? r.d[H.ZD + r.c[i] * H.ZD_ROW + H.Z_T] - r.f[part + i] : r.f[part + i];
  for (let py = 0; py < cv.height; py++) for (let px = 0; px < cv.width; px++) {
    // between the middles of the four nearest cells, as far as they are in the same room; the edge follows the wall and not the cells
    const fx = (px + 0.5) / FINE - 0.5, fy = (py + 0.5) / FINE - 0.5, x0 = Math.floor(fx), y0 = Math.floor(fy); let z = 0, best = 0, all = 0, sum = 0; if (x0 < 0 || y0 < 0 || x0 >= nx - 1 || y0 >= ny - 1) continue;
    for (let j = 0; j < 4; j++) {
      const at = r.c[base + (y0 + (j >> 1)) * nx + x0 + (j & 1)]; if (at <= 0) continue; let w = 0;
      for (let k = 0; k < 4; k++) if (r.c[base + (y0 + (k >> 1)) * nx + x0 + (k & 1)] === at) w += (1 - Math.abs(fx - x0 - (k & 1))) * (1 - Math.abs(fy - y0 - (k >> 1)));
      if (at !== z && w > best) { z = at; best = w; } all += (1 - Math.abs(fx - x0 - (j & 1))) * (1 - Math.abs(fy - y0 - (j >> 1)));
    }
    if (all < 0.4 || !z) continue;
    for (let j = 0; j < 4; j++) { const i = base + (y0 + (j >> 1)) * nx + x0 + (j & 1); if (r.c[i] === z) sum += value(i) * (1 - Math.abs(fx - x0 - (j & 1))) * (1 - Math.abs(fy - y0 - (j >> 1))); }
    const c = ramp(stops, sum / best), o = ((cv.height - 1 - py) * cv.width + px) * 4; img.data.set(c, o); img.data[o + 3] = c[3] * Math.min(1, (all - 0.4) * 5);
  }
  g.putImageData(img, 0, 0); r.pictures.set(key, cv); return cv;
}

// ---------- moving air ----------
const swarm = { r: null, level: -1, list: [], time: 0 };
const cellAt = (r, li, x, y) => H.CellAt(r.m, li, x, y);
// Between the four nearest cells of the same room, so streams bend smoothly.
function velocity(r, li, x, y) {
  const i = cellAt(r, li, x, y); if (i < 0 || r.c[i] <= 0) return null; const nx = r.m[H.M_NX], size = r.m[H.M_SIZE], fx = (x - r.m[H.M_OX]) / size - 0.5, fy = (y - r.m[H.M_OY]) / size - 0.5, x0 = Math.floor(fx), y0 = Math.floor(fy), base = li * nx * r.m[H.M_NY]; let vx = 0, vy = 0, w = 0;
  for (let k = 0; k < 4; k++) { const cx = x0 + (k & 1), cy = y0 + (k >> 1), o = base + cy * nx + cx; if (r.c[o] !== r.c[i]) continue; const u = (1 - Math.abs(fx - cx)) * (1 - Math.abs(fy - cy)); vx += r.f[A.F_VX + o] * u; vy += r.f[A.F_VY + o] * u; w += u; }
  return [vx / w, vy / w, i];
}
/// Whether air may go from one room to the next at this place: only through an opening that lets it.
const gate = (r, li, a, b, x, y) => r.links.some(l => l.level === li && l.kind <= 4 && l.open && (l.a === a && l.b === b || l.a === b && l.b === a) && Math.abs((x - l.x) * l.nx + (y - l.y) * l.ny) < 450 && Math.abs((y - l.y) * l.nx - (x - l.x) * l.ny) < l.w / 2 + 120);
// One step along the stream, mm; null at its end. Faster air takes longer steps, but not in proportion: a slow drift must still be seen.
function drift(r, li, p, seconds) {
  const v = velocity(r, li, p.x, p.y); if (!v) return null; const speed = Math.hypot(v[0], v[1]); if (speed < 0.0008) return null;
  const go = (180 + 1500 * Math.sqrt(Math.min(1, speed))) * seconds, x = p.x + v[0] / speed * go, y = p.y + v[1] / speed * go, i = cellAt(r, li, x, y), z = i < 0 ? 0 : r.c[i], from = r.c[v[2]];
  if (z !== from && !gate(r, li, from, z, x, y)) return null;
  if (z === 0) return null;
  if (p.ux !== undefined && p.ux * v[0] + p.uy * v[1] < -0.3 * speed) return null; // two streams meet head on: there it ends, or it would tremble
  return { x, y, speed, ux: v[0] / speed, uy: v[1] / speed };
}
function seed(r, li) {
  const nx = r.m[H.M_NX], per = nx * r.m[H.M_NY], size = r.m[H.M_SIZE];
  for (let k = 0; k < 40; k++) {
    // half of them start at the openings where air comes in, the others anywhere it moves
    const from = r.inlets?.[li]; if (from?.length && k < 12 && Math.random() < 0.45) { const l = from[Math.random() * from.length | 0], way = l.ab > l.ba ? 1 : -1, u = (Math.random() - 0.5) * l.w * 0.8; return { x: l.x + l.nx * way * 220 - l.ny * u, y: l.y + l.ny * way * 220 + l.nx * u }; }
    const i = Math.random() * per | 0, o = li * per + i; if (r.c[o] <= 0 || Math.hypot(r.f[A.F_VX + o], r.f[A.F_VY + o]) < 0.002) continue;
    return { x: r.m[H.M_OX] + (i % nx + Math.random()) * size, y: r.m[H.M_OY] + ((i / nx | 0) + Math.random()) * size };
  }
  return null;
}
function streaks(ctx, view, r, li, dark, time) {
  r.inlets ??= r.levels.map((_, k) => r.links.filter(l => l.level === k && l.kind <= 4 && l.open && Math.max(l.ab, l.ba) > r.most * 0.05 && (l.ab > l.ba ? l.b : l.a) !== 0));
  if (swarm.r !== r.m || swarm.level !== li) { swarm.r = r.m; swarm.level = li; swarm.list = []; swarm.time = time; }
  const seconds = Math.min(0.05, Math.max(0, (time - swarm.time) / 1000)); swarm.time = time;
  const floor = r.zones.filter(z => z.level === li).reduce((a, z) => a + z.area, 0), want = Math.min(320, Math.round(40 + floor * 1.8));
  for (let k = 0; k < 8 && swarm.list.length < want; k++) { const p = seed(r, li); if (p) swarm.list.push({ ...p, age: 0, life: 2 + Math.random() * 3, trail: [], speed: 0 }); }
  ctx.lineCap = 'round'; ctx.lineJoin = 'round';
  swarm.list = swarm.list.filter(p => {
    p.age += seconds; const q = p.age < p.life ? drift(r, li, p, seconds) : null;
    if (q) { p.trail.push(p.x, p.y); if (p.trail.length > 72) p.trail.splice(0, 2); Object.assign(p, q); } else p.age = Math.max(p.age, p.life) + seconds;
    if (p.age > p.life + 0.5) return false; if (p.trail.length < 6) return true;
    const fade = Math.min(1, p.age * 2.5) * Math.max(0, Math.min(1, (p.life + 0.5 - p.age) * 2)), i = cellAt(r, li, p.x, p.y), cold = i >= 0 ? Math.min(1, r.f[A.F_COLD + i] / 5) : 0, col = mix(dark ? [236, 240, 244] : [70, 84, 104], dark ? [130, 200, 255] : [16, 92, 200], cold), n = p.trail.length;
    const strong = fade * (0.42 + 0.5 * Math.min(1, Math.sqrt(p.speed * 2))), thick = 1 + 1.5 * Math.min(1, Math.sqrt(p.speed * 1.5));
    for (let part = 0; part < 3; part++) { // thin and faint at the tail
      const a = Math.floor(n / 6 * part) * 2, b = Math.min(n, Math.floor(n / 6 * (part + 1)) * 2 + 2); ctx.beginPath();
      for (let k = a; k < b; k += 2) { const [x, y] = view.toScreen(p.trail[k], p.trail[k + 1]); k === a ? ctx.moveTo(x, y) : ctx.lineTo(x, y); }
      ctx.strokeStyle = css(col, strong * (part + 1) / 3); ctx.lineWidth = thick * (0.5 + part * 0.25); ctx.stroke();
    }
    return true;
  });
}
// For those who asked for less motion: the same streams as still lines with a head.
function stillLines(ctx, view, r, li, dark) {
  if (!r.lines.has(li)) {
    const nx = r.m[H.M_NX], ny = r.m[H.M_NY], size = r.m[H.M_SIZE], out = [], taken = new Set();
    for (let y = 1; y < ny; y += 5) for (let x = 1 + y % 2 * 2; x < nx; x += 5) {
      let p = { x: r.m[H.M_OX] + (x + 0.5) * size, y: r.m[H.M_OY] + (y + 0.5) * size }; const pts = [p.x, p.y];
      for (let k = 0; k < 34; k++) { const c = cellAt(r, li, p.x, p.y); if (k > 3 && taken.has(c)) break; const q = drift(r, li, p, 0.05); if (!q) break; pts.push(q.x, q.y); p = q; }
      if (pts.length > 14) { out.push(pts); for (let k = 0; k < pts.length; k += 2) taken.add(cellAt(r, li, pts[k], pts[k + 1])); }
    }
    r.lines.set(li, out);
  }
  ctx.strokeStyle = ctx.fillStyle = dark ? 'rgba(236,240,244,.55)' : 'rgba(50,70,100,.5)'; ctx.lineWidth = 1.2; ctx.lineCap = 'round';
  for (const pts of r.lines.get(li)) {
    ctx.beginPath(); for (let k = 0; k < pts.length; k += 2) { const [x, y] = view.toScreen(pts[k], pts[k + 1]); k ? ctx.lineTo(x, y) : ctx.moveTo(x, y); } ctx.stroke();
    const n = pts.length, [x, y] = view.toScreen(pts[n - 2], pts[n - 1]), [u, v] = view.toScreen(pts[n - 6], pts[n - 5]); head(ctx, x, y, Math.atan2(y - v, x - u), 5);
  }
}
function head(ctx, x, y, a, s) { ctx.beginPath(); ctx.moveTo(x + Math.cos(a) * s, y + Math.sin(a) * s); ctx.lineTo(x + Math.cos(a + 2.5) * s, y + Math.sin(a + 2.5) * s); ctx.lineTo(x + Math.cos(a - 2.5) * s, y + Math.sin(a - 2.5) * s); ctx.fill(); }

// ---------- on the plan ----------
const COLD = [28, 110, 214], HOT = [222, 100, 34];
function pill(ctx, x, y, parts, dark, strong) {
  ctx.textBaseline = 'middle'; ctx.textAlign = 'left'; let w = 0; for (const p of parts) { ctx.font = p.font; p.w = ctx.measureText(p.text).width; w += p.w; } w += (parts.length - 1) * 6; const h = 20, px = x - w / 2;
  ctx.fillStyle = dark ? 'rgba(24,28,34,.86)' : 'rgba(255,255,255,.9)'; ctx.strokeStyle = strong ?? (dark ? 'rgba(255,255,255,.16)' : 'rgba(20,30,45,.14)'); ctx.lineWidth = strong ? 2 : 1;
  ctx.beginPath(); ctx.roundRect(px - 8, y - h / 2, w + 16, h, 10); ctx.fill(); ctx.stroke(); let at = px; for (const p of parts) { ctx.font = p.font; ctx.fillStyle = p.color; ctx.fillText(p.text, at, y + 0.5); at += p.w + 6; }
}
function arrow(ctx, x, y, dx, dy, len, thick, color, dark) {
  const a = Math.atan2(dy, dx), h = thick * 1.9 + 3, bx = x - dx * len / 2, by = y - dy * len / 2, ex = x + dx * len / 2, ey = y + dy * len / 2;
  const path = grow => { const t = thick / 2 + grow, c = Math.cos(a), s = Math.sin(a), pt = (u, v) => [u * c - v * s, u * s + v * c], from = -grow, neck = len - h, tip = len + grow * 1.6; ctx.beginPath(); [[from, -t], [neck, -t], [neck, -h * 0.62 - grow], [tip, 0], [neck, h * 0.62 + grow], [neck, t], [from, t]].forEach(([u, v], i) => { const [px, py] = pt(u, v); i ? ctx.lineTo(bx + px, by + py) : ctx.moveTo(bx + px, by + py); }); ctx.closePath(); };
  path(1.6); ctx.fillStyle = dark ? 'rgba(14,18,24,.85)' : 'rgba(255,255,255,.92)'; ctx.fill(); path(0); ctx.fillStyle = color; ctx.fill(); return [ex, ey];
}
function arrows(ctx, view, r, li, dark, ink) {
  const small = '500 11px system-ui, sans-serif', least = Math.max(0.8, r.most * 0.004), texts = [];
  for (const l of r.links) {
    if (l.kind === H.L_HOLE && (l.level === li || l.level === li + 1)) {
      const up = l.ab - l.ba, q = Math.max(l.ab, l.ba); if (q < 3) continue; const [x, y] = view.toScreen(l.x, l.y), size = 9 + 7 * Math.sqrt(Math.min(1, q / r.most));
      ctx.beginPath(); ctx.arc(x, y, size, 0, 7); ctx.fillStyle = dark ? 'rgba(24,28,34,.9)' : 'rgba(255,255,255,.94)'; ctx.fill(); ctx.strokeStyle = css(up > 0 ? HOT : COLD); ctx.lineWidth = 2; ctx.stroke();
      ctx.fillStyle = css(up > 0 ? HOT : COLD); arrow(ctx, x, y, 0, up > 0 ? -1 : 1, size * 1.1, 3, css(up > 0 ? HOT : COLD), dark); texts.push([x + size + 6, y, `${up > 0 ? 'up' : 'down'} ${say.flow(q)}`, 'left']); continue;
    }
    if (l.level !== li) continue;
    if (l.kind === H.L_FAN || l.kind === H.L_FLUE) { if (l.ab + l.ba < 1) continue; const [x, y] = view.toScreen(l.x, l.y), down = l.ba > l.ab, col = down ? COLD : HOT; ctx.beginPath(); ctx.arc(x, y, 9, 0, 7); ctx.fillStyle = css(col, 0.95); ctx.fill(); ctx.fillStyle = '#fff'; ctx.font = '700 12px system-ui, sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(down ? '↓' : '↑', x, y + 0.5); texts.push([x + 13, y, `${l.kind === H.L_FAN ? 'fan' : 'chimney'} ${say.flow(Math.max(l.ab, l.ba))}`, 'left']); continue; }
    if (l.kind > 4) continue;
    const [x, y] = view.toScreen(l.x, l.y), outer = !l.a || !l.b, both = l.ab > least && l.ba > least && Math.min(l.ab, l.ba) > 0.15 * Math.max(l.ab, l.ba), wide = l.w * view.scale;
    for (const [q, way] of [[l.ab, 1], [l.ba, -1]]) {
      if (q < least || !both && q < Math.max(l.ab, l.ba)) continue;
      const to = way > 0 ? l.b : l.a, k = Math.sqrt(q / r.most), len = 15 + 33 * k, dx = l.nx * way, dy = -l.ny * way, side = both ? Math.min(12, wide * 0.24) * way : 0, col = outer ? (to ? COLD : HOT) : dark ? [214, 222, 232] : [66, 80, 100];
      const known = store.sel.has(l.id) || store.hover === l.id, sx = x + l.ny * side, sy = y + l.nx * side; arrow(ctx, sx, sy, dx, dy, len, 2.6 + 6.5 * k, css(col, l.open || known ? 1 : 0.8), dark);
      if (known || q > r.most * 0.12 && wide > 34) texts.push(Math.abs(dy) > Math.abs(dx) ? [sx + 10 + 4 * k, sy + dy * (len / 2 + 6), say.flow(q), 'left'] : [sx + dx * (len / 2 + 5), sy - 11 - 4 * k, say.flow(q), dx > 0 ? 'left' : 'right']);
    }
  }
  ctx.font = small; ctx.textBaseline = 'middle'; ctx.lineJoin = 'round'; const edge = (ctx.canvas.clientWidth || ctx.canvas.width) - 6; for (let [x, y, text, align] of texts) { const w = ctx.measureText(text).width; if (align === 'left' && x + w > edge) { x = edge - w; y += 18; } if (align === 'right' && x - w < 6) { x = 6 + w; y += 18; } ctx.textAlign = align; ctx.lineWidth = 3.5; ctx.strokeStyle = dark ? 'rgba(14,18,24,.85)' : 'rgba(255,255,255,.92)'; ctx.strokeText(text, x, y); ctx.fillStyle = ink; ctx.fillText(text, x, y); }
}
function rose(ctx, r, dark, ink, width) {
  const R = 30, x = width - R - 22, y = R + 26, north = (90 + r.north) * Math.PI / 180, dir = b => { const a = north - b * Math.PI / 180; return [Math.cos(a), -Math.sin(a)]; }; // compass bearing to a direction on the screen
  ctx.beginPath(); ctx.arc(x, y, R + 9, 0, 7); ctx.fillStyle = dark ? 'rgba(24,28,34,.82)' : 'rgba(255,255,255,.88)'; ctx.fill(); ctx.strokeStyle = dark ? 'rgba(255,255,255,.18)' : 'rgba(20,30,45,.16)'; ctx.lineWidth = 1; ctx.stroke();
  for (let b = 0; b < 360; b += 30) { const [u, v] = dir(b), q = b % 90 ? 3 : 6; ctx.beginPath(); ctx.moveTo(x + u * R, y + v * R); ctx.lineTo(x + u * (R - q), y + v * (R - q)); ctx.strokeStyle = ink; ctx.globalAlpha = b % 90 ? 0.35 : 0.7; ctx.stroke(); } ctx.globalAlpha = 1;
  const [nx, ny] = dir(0); ctx.fillStyle = ink; ctx.font = '700 10px system-ui, sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('N', x + nx * (R + 2.5), y + ny * (R + 2.5));
  const wind = r.s[H.S_WIND] / 10, [u, v] = dir(r.s[H.S_FROM]); if (wind > 0.2) arrow(ctx, x, y, -u, -v, 26, 3 + Math.min(4, wind / 3), css(COLD), dark);
  ctx.font = '600 11px system-ui, sans-serif'; ctx.lineWidth = 3; ctx.strokeStyle = dark ? 'rgba(14,18,24,.8)' : 'rgba(255,255,255,.9)'; const text = wind > 0.2 ? 'wind ' + say.wind(wind) : 'no wind'; ctx.strokeText(text, x, y + R + 20); ctx.fillStyle = ink; ctx.fillText(text, x, y + R + 20);
}

function draw(ctx, view, r) {
  if (!r || !r.zones.length) return; const li = r.levels.indexOf(store.level); if (li < 0) return;
  const cv = ctx.canvas, dark = isDark(cv), ink = dark ? '#eef2f6' : '#1f2937', nx = r.m[H.M_NX], ny = r.m[H.M_NY], size = r.m[H.M_SIZE], [x0, y0] = view.toScreen(r.m[H.M_OX], r.m[H.M_OY] + ny * size), [x1, y1] = view.toScreen(r.m[H.M_OX] + nx * size, r.m[H.M_OY]);
  ctx.save(); if (view.pass !== 'top') {
  // light: multiplied, so walls, furniture and writing underneath stay as they are
  ctx.save(); ctx.globalCompositeOperation = dark ? 'source-over' : 'multiply'; ctx.imageSmoothingEnabled = true; ctx.drawImage(picture(r, li, ui.show, dark), x0, y0, x1 - x0, y1 - y0); ctx.restore();
  if (ui.air) { ctx.save(); calmMotion() || view.time === undefined ? stillLines(ctx, view, r, li, dark) : streaks(ctx, view, r, li, dark, view.time); ctx.restore(); }
  } if (view.pass === 'floor') return void ctx.restore();
  // what stands in a draught
  for (const x of r.findings) if ((x.rule === A.BED_DRAUGHT || x.rule === A.SEAT_DRAUGHT) && x.level === store.level && x.sev >= A.WARN) {
    const f = rec(x.id); if (!f) continue; const c = HBStore.Cos(f.facing), s = HBStore.Sin(f.facing), hw = f.width / 2 + 60, hd = f.depth / 2 + 60; ctx.beginPath(); [[-hd, -hw], [hd, -hw], [hd, hw], [-hd, hw]].forEach(([u, v], i) => { const p = view.toScreen(f.x + c * u - s * v, f.y + s * u + c * v); i ? ctx.lineTo(...p) : ctx.moveTo(...p); }); ctx.closePath();
    ctx.lineWidth = 2; ctx.setLineDash([6, 4]); ctx.strokeStyle = x.sev === A.BAD ? (dark ? '#ff7a8a' : '#c81e3c') : (dark ? '#ffb454' : '#b45309'); ctx.stroke(); ctx.setLineDash([]);
  }
  arrows(ctx, view, r, li, dark, ink);
  for (const z of r.zones) {
    if (z.level !== li || z.area * view.scale * view.scale * 1e6 < 3600) continue; const [x, y] = view.toScreen(z.x, z.y), bold = '650 13px system-ui, sans-serif', thin = '500 11px system-ui, sans-serif', dim = dark ? '#aeb9c6' : '#5b6878', roomy = Math.sqrt(z.area) * 1000 * view.scale > 118;
    const parts = [{ text: say.temp(z.t), font: bold, color: ink }]; if (roomy) parts.push({ text: `air ${num(z.ach, z.ach < 3 ? 1 : 0)}/h`, font: thin, color: dim });
    const near = r.links.some(l => l.kind === H.L_HOLE && (l.level === li || l.level === li + 1) && (([u, v]) => Math.abs(u - x) < 75 && Math.abs(v - y - 20) < 26)(view.toScreen(l.x, l.y)));
    const name = (view.taken ?? []).find(b => Math.abs(b[0] + b[2] / 2 - x) < 90 && Math.abs(b[1] + b[3] / 2 - y) < 70); // under the room's name
    pill(ctx, name ? name[0] + name[2] / 2 : x, name ? name[1] + name[3] + 14 : y + (near ? 50 : 20), parts, dark, ui.focus === z.z ? (dark ? '#7db7ff' : '#1d6fe0') : null); 
  }
  rose(ctx, r, dark, ink, (cv.clientWidth || cv.width) - 74);
  ctx.restore();
}

// ---------- the panel ----------
const STYLE = `
.hbd{--note:#5b6878;--line:color-mix(in srgb,currentColor 14%,transparent);--soft:color-mix(in srgb,currentColor 6%,transparent);--dim:color-mix(in srgb,currentColor 66%,transparent);--blue:#1d6fe0;--bad:#c81e3c;--warn:#b45309;--good:#15803d;font-size:13px;line-height:1.4;display:grid;gap:14px;grid-template-columns:minmax(0,1fr)}
.hbd.dark{--note:#aeb9c6;--blue:#7db7ff;--bad:#ff8a98;--warn:#ffb454;--good:#6ee7a0}
.hbd h4{margin:0 0 6px;font-size:12px;font-weight:650;color:var(--dim)}
.hbd button{font:inherit;color:inherit;cursor:pointer}
.hbd :focus-visible{outline:2px solid var(--blue);outline-offset:1px}
.hbd .chips{display:grid;grid-template-columns:1fr 1fr;gap:6px}
.hbd .chips button,.hbd .seg button{border:1px solid var(--line);background:none;border-radius:8px;padding:6px 8px;text-align:left;margin:0}
.hbd .seg{display:flex}.hbd .seg button{flex:1;text-align:center;border-radius:0;margin-left:-1px}.hbd .seg button:first-child{border-radius:8px 0 0 8px;margin:0}.hbd .seg button:last-child{border-radius:0 8px 8px 0}
.hbd button[aria-pressed=true]{border-color:var(--blue);background:color-mix(in srgb,var(--blue) 14%,transparent);font-weight:600;position:relative}
.hbd .stats{display:grid;grid-template-columns:1fr 1fr;gap:1px;background:var(--line);border:1px solid var(--line);border-radius:10px;overflow:hidden}
.hbd .stats>div{background:var(--hbd-bg,Canvas);padding:8px 10px}.hbd .stats b{display:block;font-size:18px;font-weight:650;line-height:1.25}.hbd .stats span{color:var(--dim);font-size:12px}
.hbd .legend{height:8px;border-radius:4px;margin-top:8px}.hbd .marks{display:flex;justify-content:space-between;color:var(--dim);font-size:11px;margin-top:2px}
.hbd .find{display:grid;gap:6px}.hbd .find button{display:grid;grid-template-columns:18px minmax(0,1fr);gap:0 8px;text-align:left;border:1px solid var(--line);background:none;border-radius:9px;padding:8px 10px;margin:0;width:100%}
.hbd .find button:hover{background:var(--soft)}.hbd .find i{font-style:normal;font-weight:700;text-align:center;border-radius:50%;width:18px;height:18px;line-height:18px;font-size:12px;color:var(--hbd-bg,Canvas)}
.hbd .find b{font-weight:600}.hbd .find small{grid-column:2;color:var(--dim);font-size:12px}
.hbd .s3 i{background:var(--bad)}.hbd .s2 i{background:var(--warn)}.hbd .s1 i{background:var(--note)}.hbd .s0 i{background:var(--good)}
.hbd .rooms{overflow-x:auto}.hbd table{border-collapse:collapse;width:100%;font-variant-numeric:tabular-nums;font-size:12px}.hbd th{font-weight:500;color:var(--dim);text-align:right;padding:3px 5px;vertical-align:bottom;line-height:1.2}.hbd td{text-align:right;padding:5px;border-top:1px solid var(--line);white-space:nowrap}.hbd th:first-child,.hbd td:first-child{text-align:left;padding-left:0}
.hbd td button{border:0;background:none;padding:0;text-align:left;white-space:normal}.hbd td button:hover{text-decoration:underline}.hbd tr.on td{background:color-mix(in srgb,var(--blue) 12%,transparent)}.hbd .hi{color:var(--bad);font-weight:650}.hbd .mid{color:var(--warn);font-weight:600}.hbd tr.floor td{border:0;color:var(--dim);padding-top:9px}
.hbd summary{cursor:pointer;font-weight:600}.hbd .rows{display:grid;gap:9px;margin-top:10px}.hbd label.row{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:2px 8px;align-items:center}.hbd label.row output{color:var(--dim);font-variant-numeric:tabular-nums}.hbd label.row input[type=range]{grid-column:1/3;width:100%;margin:0;accent-color:var(--blue)}
.hbd label.row select{font:inherit;color:inherit;background:var(--hbd-bg,Canvas);border:1px solid var(--line);border-radius:6px;padding:3px 6px;max-width:170px}.hbd label.tick{display:flex;gap:8px;align-items:center}.hbd label.tick input{accent-color:var(--blue);margin:0}
.hbd .pick{border:1px solid var(--blue);border-radius:9px;padding:8px 10px;display:flex;gap:8px;align-items:center;justify-content:space-between}.hbd .pick button{border:1px solid var(--line);background:var(--soft);border-radius:7px;padding:4px 9px;white-space:nowrap;margin:0}
.hbd p{margin:0;color:var(--dim);font-size:12px}`;
function make(tag, props = {}, ...kids) { const e = document.createElement(tag); for (const [k, v] of Object.entries(props)) k in e ? e[k] = v : e.setAttribute(k, v); e.append(...kids.filter(x => x != null)); return e; }
const pressed = (b, on) => (b.setAttribute('aria-pressed', on), b);
const levelName = (r, li) => r.levels.length < 2 ? '' : li === 0 ? 'Ground floor' : li === 1 ? 'Upstairs' : `Floor ${li + 1}`;

let stopPanel = null;
function panel(el, r) {
  stopPanel?.(); current = r; el.replaceChildren(); if (!document.getElementById('hbd-style')) document.head.append(make('style', { id: 'hbd-style', textContent: STYLE }));
  const box = make('div', { className: 'hbd' }), dark = isDark(el); box.classList.toggle('dark', dark); { let e = el, c = ''; while (e && !(c = getComputedStyle(e).backgroundColor, (c.match(/[\d.]+/g)?.[3] ?? 1) > 0.5)) e = e.parentElement; if (e) box.style.setProperty('--hbd-bg', c); }
  el.append(box); const live = make('div'), pick = make('div'); live.style.cssText = pick.style.cssText = 'display:grid;gap:14px;grid-template-columns:minmax(0,1fr)';
  const own = () => { ui.preset = ''; for (const b of chips.children) pressed(b, false); };

  const chips = make('div', { className: 'chips' }, ...PRESETS.map(([id, name, set]) => pressed(make('button', { type: 'button', textContent: name, onclick: () => { const keep = [H.S_INSUL, H.S_TIGHT, H.S_SHELTER, H.S_LAT, H.S_IN, H.S_DESIGN].map(k => [k, S0[k]]); set(S0); for (const [k, v] of keep) S0[k] = v; ui.preset = id; ui.show = id === 'breeze' ? 'speed' : ui.show === 'speed' ? 'warm' : ui.show; controls(); go(); } }), ui.preset === id)));
  const shows = make('div', { className: 'seg' }), legend = make('div');
  const drawShows = () => {
    shows.replaceChildren(...[['warm', 'Warmth'], ['draught', 'Draught'], ['speed', 'Air speed']].map(([id, name]) => pressed(make('button', { type: 'button', textContent: name, onclick: () => { ui.show = id; drawShows(); emit('view'); } }), ui.show === id)));
    const stops = MAPS[ui.show][dark ? 'dark' : 'light'], lo = ui.show === 'warm' ? 8 : stops[0][0], hi = ui.show === 'warm' ? 32 : stops.at(-1)[0], marks = ui.show === 'warm' ? [8, 14, 20, 26, 32].map(say.full) : ui.show === 'draught' ? ['nobody', '1 in 5 feel it', 'most do'] : [0, hi / 2, hi].map(say.speed);
    legend.replaceChildren(make('div', { className: 'legend', style: `background:linear-gradient(90deg,${Array.from({ length: 13 }, (_, i) => { const c = ramp(stops, lo + (hi - lo) * i / 12); return css(c, Math.max(0.12, c[3] / 255)); }).join(',')})` }), make('div', { className: 'marks' }, ...marks.map(m => make('span', { textContent: m }))));
  };
  const air = make('label', { className: 'tick' }, make('input', { type: 'checkbox', checked: ui.air, onchange: e => { ui.air = e.target.checked; emit('view'); } }), 'Show the air moving');

  // weather and house: built once, so a slider being dragged is never replaced under the hand
  const rows = make('div', { className: 'rows' }), more = make('details', { open: ui.open, ontoggle: e => { ui.open = e.target.open; } }, make('summary', { textContent: 'Weather and house' }), rows);
  function slide(name, field, lo, hi, step, text) { const out = make('output', { textContent: text(S0[field]) }); return make('label', { className: 'row' }, make('span', { textContent: name }), out, make('input', { type: 'range', min: lo, max: hi, step, value: S0[field], oninput: e => { S0[field] = +e.target.value; out.textContent = text(S0[field]); own(); go(); } })); }
  const choose = (name, field, words) => make('label', { className: 'row' }, make('span', { textContent: name }), make('select', { onchange: e => { S0[field] = +e.target.value; own(); go(); } }, ...words.map((w, i) => make('option', { value: i, textContent: w, selected: S0[field] === i }))));
  const tick = (name, field) => make('label', { className: 'tick' }, make('input', { type: 'checkbox', checked: S0[field] === 1, onchange: e => { S0[field] = e.target.checked ? 1 : 0; S0[H.S_LISTED] = 0; own(); go(); } }), name);
  function controls() {
    for (const [i, b] of [...chips.children].entries()) pressed(b, PRESETS[i][0] === ui.preset); drawShows();
    const flue = r.links.some(l => l.kind === H.L_FLUE), north = make('output', { textContent: `${point((360 - store.table[S.NORTH]) % 360)} is up` });
    rows.replaceChildren(...[
      tick('All windows open', H.S_WINDOWS), tick('All inner doors shut', H.S_DOORS), tick('Kitchen hood and bath fans on', H.S_FANS),
      slide('Outdoors', H.S_OUT, -250, 400, 10, v => say.full(v / 10)), slide('Heated to', H.S_IN, 150, 250, 5, v => say.full(v / 10)), slide('Wind', H.S_WIND, 0, 150, 5, v => say.wind(v / 10)), slide('Wind from', H.S_FROM, 0, 345, 15, v => `${point(v)}, ${v}°`),
      make('label', { className: 'row' }, make('span', { textContent: 'The plan faces' }), north, make('input', { type: 'range', min: 0, max: 345, step: 15, value: store.table[S.NORTH], oninput: e => { north.textContent = `${point((360 - +e.target.value) % 360)} is up`; }, onchange: e => setHouse({ north: +e.target.value }, 'North turned') })),
      slide('Time of day', H.S_HOUR, 0, 23, 1, v => `${v}:00, sun time`), slide('Month', H.S_MONTH, 1, 12, 1, v => MONTHS[v - 1]), slide('Clear sky', H.S_SUN, 0, 100, 10, v => v + ' %'), slide('Latitude', H.S_LAT, 0, 65, 5, v => v + '° north'),
      choose('Around the house', H.S_SHELTER, ['Open land', 'Some houses and trees', 'Well sheltered']), choose('Insulation', H.S_INSUL, ['None, single glass', 'Some, older house', 'As new houses must have', 'Passive house']), choose('Air tightness', H.S_TIGHT, ['Very leaky', 'Older house', 'New house', 'Passive house']),
      choose('Heating', H.S_HVAC, ['Heaters in the plan', 'Off', 'Every room heated', 'Every room heated and cooled']), slide('Coldest day', H.S_DESIGN, -400, 100, 10, v => say.full(v / 10)), flue ? choose('Fireplace', H.S_FIRE, ['Damper shut', 'Damper open', 'Burning']) : null,
    ].filter(Boolean));
  }
  const go = () => rerun(refresh);

  function refresh() {
    const h = i => r.d[i];
    if (!r.zones.length) { live.replaceChildren(make('p', { textContent: H.Text(H.NO_HOUSE) })); return; }
    const heating = h(H.H_HEATING) >= h(H.H_COOLING), stat = (big, small) => make('div', {}, make('b', { textContent: big }), make('span', { textContent: small }));
    const warm = h(H.H_TMAX) - h(H.H_TMIN) < 0.6 ? say.full(h(H.H_TMAX)) : `${say.temp(h(H.H_TMIN), 0)} to ${say.full(h(H.H_TMAX))}`;
    const ach = h(H.H_ACH), stats = make('div', { className: 'stats' }, stat(`${num(ach, ach < 3 ? 2 : 0)} an hour`, 'times all air is renewed'), stat(warm, 'in the rooms'), stat(say.power(Math.max(0, h(H.H_FABRIC) + h(H.H_VENT))), `heat lost, ${num(100 * Math.max(0, h(H.H_VENT)) / Math.max(1, h(H.H_FABRIC) + h(H.H_VENT)))} % with the air`), stat(say.power(heating ? h(H.H_HEATING) : h(H.H_COOLING)), r.s[H.S_HVAC] === H.HV_OFF ? 'heating and cooling are off' : heating ? `heating now, ${say.power(h(H.H_DESIGN))} on the coldest day` : 'cooling now'));
    const card = x => { const z = r.zones[x.zone - 1], piece = x.rule === A.SEAT_DRAUGHT && rec(x.id), what = [piece ? PIECES[piece.type] ?? '' : '', z ? z.name + (r.levels.length > 1 ? `, ${levelName(r, z.level).toLowerCase()}` : '') : '', valueText(x)].filter(Boolean).join('. '); return make('button', { type: 'button', className: 's' + x.sev, onclick: () => show(x) }, make('i', { textContent: x.sev === A.GOOD ? '✓' : x.sev === A.NOTE ? 'i' : '!', ariaHidden: 'true' }), make('b', { textContent: A.Text(x.rule) }), what ? make('small', { textContent: what }) : null, A.Fix(x.rule) ? make('small', { textContent: A.Fix(x.rule) }) : null); };
    const wrong = r.findings.filter(x => x.sev > 0), good = r.findings.filter(x => x.sev === 0);
    const lines = []; r.levels.forEach((_, li) => {
      const here = r.zones.filter(z => z.level === li); if (!here.length) return; if (r.levels.length > 1) lines.push(make('tr', { className: 'floor' }, make('td', { colSpan: 5, textContent: levelName(r, li) })));
      for (const z of here) { const cold = z.heated && r.s[H.S_HVAC] !== H.HV_OFF && r.s[H.S_OUT] < 140 && z.t < r.s[H.S_IN] / 10 - 1; lines.push(make('tr', { className: ui.focus === z.z ? 'on' : '' }, make('td', {}, make('button', { type: 'button', textContent: z.name, onclick: () => { ui.focus = ui.focus === z.z ? 0 : z.z; goLevel(r.levels[z.level]); refresh(); emit('view'); } })), make('td', { textContent: say.temp(z.t), className: cold ? 'mid' : '' }), make('td', { textContent: say.flow(z.fresh) }), make('td', { textContent: say.power(Math.max(0, z.loss)) }), make('td', { textContent: z.people ? num(Math.round(z.co2 / 100) * 100) : '', className: z.people && z.co2 > 2500 ? 'hi' : z.people && z.co2 > 1600 ? 'mid' : '' }))); }
    });
    live.replaceChildren(...[H.Text(r.m[H.M_CODE]) ? make('p', { textContent: H.Text(r.m[H.M_CODE]) }) : null, stats,
      wrong.length ? make('section', {}, make('h4', { textContent: `Could be better (${wrong.length})` }), make('div', { className: 'find' }, ...wrong.map(card))) : null, good.length ? make('section', {}, make('h4', { textContent: 'Works well' }), make('div', { className: 'find' }, ...good.map(card))) : null,
      make('section', { className: 'rooms' }, make('h4', { textContent: 'Rooms' }), make('table', {}, make('thead', {}, make('tr', {}, ...['Room', 'Warmth', 'Outdoor air in', 'Heat lost', 'CO₂ by morning'].map(t => make('th', { textContent: t })))), make('tbody', {}, ...lines))),
      make('p', { textContent: 'A sketch-level estimate to compare ideas with. It does not replace a heating load calculation or a flow simulation.' })].filter(Boolean));
  }
  function show(x) { if (x.level && store.level !== x.level) goLevel(x.level); ui.focus = x.id ? 0 : x.zone; if (x.id || x.other) select([x.id, x.other].filter(Boolean)); refresh(); emit('view'); }
  // a selected window or door can be opened by itself
  function picked() {
    const id = store.sel.size === 1 ? [...store.sel][0] : 0, l = id ? r.links.find(l => l.id === id && l.kind <= 4) : null; if (!l || l.kind === S.OP_PASSAGE) { pick.replaceChildren(); pick.hidden = true; return; } pick.hidden = false;
    const outer = !l.a || !l.b, isOpen = H.IsOpen(S0, l.kind, outer, id), flow = Math.max(l.ab, l.ba);
    pick.replaceChildren(make('div', { className: 'pick' }, make('span', { textContent: `${H.KindName(l.kind)}, ${isOpen ? 'open' : 'shut'}: ${say.flow(flow)}` }), make('button', { type: 'button', textContent: isOpen ? 'Shut it' : 'Open it', onclick: () => { toggle(id); own(); rerun(() => { refresh(); picked(); }); } })));
  }
  controls(); refresh(); picked();
  box.append(make('section', {}, chips), pick, make('section', {}, shows, legend), air, live, more);
  const off = on('sel', () => el.isConnected && box.isConnected ? picked() : stopPanel?.()), offView = on('view', () => { if (box.isConnected && units !== store.units) { units = store.units; controls(); refresh(); picked(); } }); let units = store.units; stopPanel = () => { off(); offView(); stopPanel = null; };
}
/// Opens an opening that is shut, or the other way round, for this page's weather only: the house itself knows no open windows.
function toggle(id) {
  const list = [...S0.slice(H.S_LIST, H.S_LIST + S0[H.S_LISTED])].filter(i => HBStore.Find(store.table, i) >= 0), i = list.indexOf(id); i >= 0 ? list.splice(i, 1) : list.push(id);
  if (list.length > H.MAX_LISTED) list.shift(); S0[H.S_LISTED] = list.length; list.forEach((v, k) => { S0[H.S_LIST + k] = v; });
}

export default {
  id: 'draft', title: 'Air and warmth', about: 'Where air comes in, moves and leaves, and which rooms are cold, stuffy or draughty.',
  animate: true, // draw wants to be called every frame, with view.time in ms
  async run(tick) { let r, then; do { again++; then = changes; r = await compute(tick); } while (r && then !== changes); if (r) current = r; return r; },
  draw, panel,
};
