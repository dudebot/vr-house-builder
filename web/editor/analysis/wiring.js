// Wiring and pipes over the plan, with the signs electricians use, and what they add up to: the panel schedule, warnings,
// a rough list of material. Core/HBServices.cs draws them, Core/HBWiring.cs measures them; here is only the drawing and the words.
import * as K from '../../kernel.js';
import { store, on, emit, say, commit, undo, newGroup, select, goLevel } from '../store.js';
const { HBSchema: S, HBStore, HBEdit, HBServices: V, HBWiring: W } = K;
const SIGNS = 'signs', ROUTES = 'routes';

// what the user chose; it stays while the page is open. look: signs joined by arcs, or the lines where they really run
const ui = { look: SIGNS, wires: true, pipes: false, pinned: -1, hover: -1, mark: null, last: null };
const lit = () => ui.hover >= 0 ? ui.hover : ui.pinned;
on('open', () => { ui.last = ui.mark = null; ui.pinned = ui.hover = -1; });

// ---------- drawing them with Core ----------
const memory = V.New(), numbers = W.New(); // of the measuring; a press has its own, so the two never meet
/// Draws the wiring (HBServices.ELECTRIC) or the pipes (HBServices.PLUMBING) of the whole house afresh, or takes out what was
/// drawn. One step to undo. Gives { ok, text, before, after }, the last two as totals().
export function applyServices(what, clear = false) {
  const t = store.table, w = V.New(), before = totals(t); let code;
  V.Begin(t, w, what, clear ? 1 : 0); while ((code = V.Step(t, w, 20000)) === V.WORKING);
  if (code !== V.READY) { const text = `${what === V.ELECTRIC ? 'Wiring' : 'Pipes'}: ${V.Text(code)}.`; say(text, true); return { ok: false, text }; }
  // which services the house code has drawn again on the other side: bit 0 pipes, bit 1 wiring
  const bit = what === V.ELECTRIC ? 2 : 1, wants = clear ? t[S.WANTS] & ~bit : t[S.WANTS] | bit, group = newGroup(), text = V.Summary(w), ops = HBEdit.NewBatch(HBEdit.MAX_OPS), name = what === V.ELECTRIC ? 'wiring' : 'pipes'; let sent = 0;
  const put = () => { if (!commit(ops, name, group)) { if (sent) undo(); return false; } sent++; return true; };
  if (wants !== t[S.WANTS]) { HBEdit.AddHeader(ops, t[S.GRID_KIND], t[S.GRID_SIZE], t[S.NORTH], wants); if (!put()) return { ok: false, text: 'That did not work.' }; }
  while (V.NextBatch(w, ops) > 0) if (!put()) return { ok: false, text: 'That did not work.' };
  const after = totals(store.table); say(text); return { ok: true, text, before, after };
}
function measure(t, w = memory, m = numbers) { W.Begin(t, w, m); while (!W.Step(t, w, m, 50000)); return m; }
/// { cable, splices, circuits, pipe, hot } in mm.
export function totals(t) { const m = measure(t, V.New(), W.New()); return { cable: m[W.CABLE], splices: m[W.SPLICES], circuits: m[W.CIRCUITS], pipe: m[W.COLD_PIPE] + m[W.HOT_PIPE] + m[W.DRAIN_PIPE] + m[W.VENT_PIPE], hot: m[W.HOT_PIPE] }; }

// ---------- the result ----------
async function run(tick) {
  const t = store.table, w = V.New(), m = W.New(); W.Begin(t, w, m); let code;
  while (!(code = W.Step(t, w, m, 4000))) if (tick && await tick() === false) return null;
  if (code === 2) return null;
  const r = { m, version: store.version, devices: new Map(), circuits: [], warnings: [], taps: [], links: [] }, C = (c, k) => W.Circuit(m, c, k);
  for (let i = 0; i < W.DeviceCount(m); i++) { const o = W.Device(m, i, W.D_REC); r.devices.set(t[o], { circuit: W.Device(m, i, W.D_CIRCUIT), room: W.Device(m, i, W.D_ROOM), gfci: W.Device(m, i, W.D_GFCI) === 1, piece: W.PieceType(W.Device(m, i, W.D_PIECE)), style: W.PieceStyle(W.Device(m, i, W.D_PIECE)) }); }
  for (let c = 0; c < 100; c++) if (C(c, W.C_LINES)) r.circuits.push({ no: c, name: W.CircuitText(t, w, m, c), cable: C(c, W.C_CABLE), home: C(c, W.C_HOME), va: C(c, W.C_VA), volts: C(c, W.C_VOLTS), breaker: C(c, W.C_BREAKER), gauge: C(c, W.C_GAUGE), load: C(c, W.C_LOAD), drop: C(c, W.C_DROP) / 10, afci: C(c, W.C_AFCI) === 1, gfci: C(c, W.C_GFCI) > 0, outlets: C(c, W.C_OUTLETS), lights: C(c, W.C_LIGHTS), splices: C(c, W.C_SPLICES) });
  for (let i = 0; i < m[W.WARNINGS]; i++) { const [code, id, level, x, y, value] = [0, 1, 2, 3, 4, 5].map(k => W.Warning(m, i, k)); r.warnings.push({ code, id, level, x, y, value, text: W.WarningText(m, i) }); }
  // several slow taps are one thing to look at; the list of taps further down has them all
  const slow = r.warnings.filter(q => q.code === W.SLOW_HOT).sort((a, b) => b.value - a.value); if (slow.length > 1) { r.warnings = r.warnings.filter(q => q.code !== W.SLOW_HOT); r.warnings.push({ ...slow[0], text: `Hot water takes over 30 s to reach ${slow.length} taps, up to ${Math.round(slow[0].value / 10)} s.` }); }
  for (let i = 0; i < m[W.TAPS]; i++) r.taps.push({ id: W.Tap(m, i, 0), pipe: W.Tap(m, i, 1), wait: W.Tap(m, i, 2) / 10 });
  order = r.circuits.map(c => c.no); for (const c of r.circuits) { links(t, r, c.no); if (tick && await tick() === false) return null; }
  return r;
}
const each = (t, kind, fn) => { for (let i = 0; i < t[S.COUNT]; i++) { const o = HBStore.At(i); if (t[o + S.KIND] === kind) fn(o); } };
const CABLE = S.EL_CABLE, isLine = (t, o) => t[o + S.R_TYPE] === CABLE;

/// Which box is joined to which, read off the drawn lines: every box hangs on the nearest one that is nearer to the panel.
function links(t, r, no) {
  const lift = o => t[HBStore.Find(t, t[o + S.LEVEL]) + S.LV_ELEV], pts = [], lines = [], at = (x, y, z) => { let i = pts.findIndex(p => Math.hypot(p.x - x, p.y - y, p.z - z) < 5); if (i < 0) { i = pts.length; pts.push({ x, y, z, id: 0, next: [] }); } return i; };
  each(t, S.K_ELECTRICAL, o => { if (isLine(t, o) && t[o + S.R_SIZE] === no) { const z = lift(o); lines.push([t[o + S.X0], t[o + S.Y0], t[o + S.R_Z0] + z, t[o + S.R_X1], t[o + S.R_Y1], t[o + S.R_Z1] + z]); } });
  const foot = (l, p) => { const u = [l[3] - l[0], l[4] - l[1], l[5] - l[2]], v = [p.x - l[0], p.y - l[1], p.z - l[2]], n = u[0] ** 2 + u[1] ** 2 + u[2] ** 2, k = n ? Math.max(0, Math.min(1, (u[0] * v[0] + u[1] * v[1] + u[2] * v[2]) / n)) : 0, q = { x: l[0] + k * u[0], y: l[1] + k * u[1], z: l[2] + k * u[2] }; return { k, q, off: Math.hypot(q.x - p.x, q.y - p.y, q.z - p.z) }; };
  let panel = null; each(t, S.K_ELECTRICAL, o => {
    if (isLine(t, o)) return; const p = { x: t[o + S.R_X1], y: t[o + S.R_Y1], z: t[o + S.R_Z1] + lift(o) };
    if (t[o + S.R_TYPE] === S.EL_PANEL) { panel ??= { p, id: t[o] }; return; } if ((t[o + S.R_AUTO] !== 1 || t[o + S.R_SIZE] === no) && lines.some(l => foot(l, p).off < 5)) pts[at(p.x, p.y, p.z)].id = t[o];
  });
  for (const l of lines) { at(l[0], l[1], l[2]); at(l[3], l[4], l[5]); } const roots = [];
  if (panel) for (const l of lines) { const f = foot(l, panel.p); if (f.off < 260) roots.push(at(f.q.x, f.q.y, f.q.z)); }
  for (let i = 0; i < lines.length; i++) for (let j = 0; j < i; j++) { const c = crossing(lines[i], lines[j]); if (c) at(...c); }
  for (const l of lines) { const onIt = pts.map((p, i) => ({ i, ...foot(l, p) })).filter(f => f.off < 5).sort((a, b) => a.k - b.k); for (let i = 1; i < onIt.length; i++) { const a = onIt[i - 1].i, b = onIt[i].i, d = Math.hypot(pts[a].x - pts[b].x, pts[a].y - pts[b].y, pts[a].z - pts[b].z); if (a !== b) { pts[a].next.push([b, d]); pts[b].next.push([a, d]); } } }
  const from = starts => { const d = pts.map(() => Infinity), todo = new Set(starts); for (const s of starts) d[s] = 0; while (todo.size) { let u = -1; for (const i of todo) if (u < 0 || d[i] < d[u]) u = i; todo.delete(u); for (const [v, l] of pts[u].next) if (d[u] + l < d[v]) { d[v] = d[u] + l; todo.add(v); } } return d; };
  const home = from(roots), boxes = pts.map((p, i) => i).filter(i => pts[i].id && home[i] < Infinity).sort((a, b) => home[a] - home[b]);
  boxes.forEach((b, i) => {
    if (!i) { r.links.push({ no, a: panel.id, b: pts[b].id, way: home[b], home: true }); return; }
    const d = from([b]); let best = boxes[0]; for (let j = 0; j < i; j++) if (d[boxes[j]] < d[best]) best = boxes[j];
    // where the lines meet over a switch, the light may be a little nearer than the switch itself: two-way switches of one room, or of one stair, belong together
    const two = i => W.TwoWay(t, HBStore.Find(t, pts[i].id)), room = i => r.devices.get(pts[i].id).room, level = i => t[HBStore.Find(t, pts[i].id) + S.LEVEL]; let mate = -1;
    if (two(b)) for (let j = 0; j < i; j++) { const a = boxes[j]; if (two(a) && (room(a) === room(b) || level(a) !== level(b)) && d[a] < d[best] + 3000 && (mate < 0 || d[a] < d[mate])) mate = a; }
    if (mate >= 0) best = mate; r.links.push({ no, a: pts[best].id, b: pts[b].id, way: d[best], home: false, two: mate >= 0 });
  });
}
function crossing(a, b) {
  const u = [a[3] - a[0], a[4] - a[1], a[5] - a[2]], v = [b[3] - b[0], b[4] - b[1], b[5] - b[2]], w = [a[0] - b[0], a[1] - b[1], a[2] - b[2]], dot = (p, q) => p[0] * q[0] + p[1] * q[1] + p[2] * q[2], A = dot(u, u), B = dot(u, v), C = dot(v, v), D = dot(u, w), E = dot(v, w), den = A * C - B * B; if (den <= 1e-6 * A * C) return null;
  const i = (B * E - C * D) / den, j = (A * E - B * D) / den; if (i < 0 || i > 1 || j < 0 || j > 1) return null; const p = [0, 1, 2].map(k => a[k] + i * u[k]), q = [0, 1, 2].map(k => b[k] + j * v[k]); return Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]) < 4 ? p : null;
}

// ---------- colours ----------
const HUES = [[212, 78, 42], [14, 80, 46], [150, 72, 31], [282, 52, 50], [36, 92, 38], [190, 85, 33], [330, 64, 46], [92, 62, 32], [248, 60, 56], [0, 62, 40], [172, 60, 30], [308, 45, 42]];
const dark = () => { const p = css('--paper'); const m = /^#(..)(..)(..)$/.exec(p.trim()); return m ? parseInt(m[1], 16) + parseInt(m[2], 16) + parseInt(m[3], 16) < 380 : false; };
let look = null; const css = n => (look ??= getComputedStyle(document.documentElement)).getPropertyValue(n);
/// In the order of the schedule: circuits next to each other in it get colours that lie far apart. After twelve they come again, so the numbers are always there too.
let order = [];
function colour(no, night) { const [h, s, l] = HUES[Math.max(0, order.indexOf(no)) % HUES.length]; return night ? `hsl(${h} ${Math.min(80, s)}% ${l + 26}%)` : `hsl(${h} ${s}% ${l}%)`; }
const PIPES = { [S.PL_COLD]: ['Cold', '#1f6fd6', '#6fb0ff'], [S.PL_HOT]: ['Hot', '#d6302a', '#ff8378'], [S.PL_DRAIN]: ['Drain', '#6b6257', '#b3a797'], [S.PL_VENT]: ['Vent', '#5d8f74', '#8fc7a8'] };

// ---------- the plan ----------
function draw(ctx, view, r) {
  look = null; const t = store.table, level = store.level, night = dark(), ink = css('--ink') || '#222', paper = css('--floor') || '#fff', size = Math.max(4.6, Math.min(12, 95 * view.scale)); ctx.lineCap = ctx.lineJoin = 'round';
  if (ui.pipes) pipes(ctx, view, t, level, night, paper);
  if (ui.wires) { if (ui.look === ROUTES || lit() >= 0) routes(ctx, view, t, level, night); if (ui.look === SIGNS) arcs(ctx, view, t, r, level, night, size); signs(ctx, view, t, r, level, night, size, ink, paper); }
  if (ui.mark && ui.mark.level === level) { const [x, y] = view.toScreen(ui.mark.x, ui.mark.y); ctx.strokeStyle = css('--bad') || '#b3261e'; ctx.lineWidth = 2.5; ctx.beginPath(); ctx.arc(x, y, 17, 0, 7); ctx.stroke(); ctx.globalAlpha = 0.35; ctx.beginPath(); ctx.arc(x, y, 24, 0, 7); ctx.stroke(); ctx.globalAlpha = 1; }
}
const faded = no => lit() >= 0 && lit() !== no ? 0.16 : 1;

/// The lines where they really run, seen from above. Circuits that share a wall lie side by side.
function routes(ctx, view, t, level, night) {
  const h = lit(), nos = []; each(t, S.K_ELECTRICAL, o => { if (isLine(t, o) && !nos.includes(t[o + S.R_SIZE])) nos.push(t[o + S.R_SIZE]); }); nos.sort((a, b) => a - b);
  each(t, S.K_ELECTRICAL, o => {
    const no = t[o + S.R_SIZE]; if (!isLine(t, o) || t[o + S.LEVEL] !== level || (ui.look === SIGNS && no !== h)) return;
    const a = view.toScreen(t[o + S.X0], t[o + S.Y0]), b = view.toScreen(t[o + S.R_X1], t[o + S.R_Y1]), l = Math.hypot(b[0] - a[0], b[1] - a[1]); if (l < 1) return;
    // the same side whichever way a line was written
    const flip = a[0] > b[0] + 0.5 || (Math.abs(a[0] - b[0]) <= 0.5 && a[1] > b[1]) ? -1 : 1, by = h === no ? 0 : (nos.indexOf(no) - (nos.length - 1) / 2) * Math.min(1.5, 9 / nos.length) * flip, nx = -(b[1] - a[1]) / l * by, ny = (b[0] - a[0]) / l * by;
    ctx.globalAlpha = faded(no) * (ui.look === SIGNS ? 0.55 : 1); ctx.strokeStyle = colour(no, night); ctx.lineWidth = h === no ? (ui.look === SIGNS ? 6 : 3.4) : 1.5; ctx.beginPath(); ctx.moveTo(a[0] + nx, a[1] + ny); ctx.lineTo(b[0] + nx, b[1] + ny); ctx.stroke();
  });
  ctx.globalAlpha = 1;
}

/// Where the sign of a device stands on the screen, and which way is away from the wall.
function spot(view, t, o, size) {
  const p = view.toScreen(t[o + S.X0], t[o + S.Y0]), q = view.toScreen(t[o + S.R_X1], t[o + S.R_Y1]), l = Math.hypot(p[0] - q[0], p[1] - q[1]), wall = l > 0.4, nx = wall ? (p[0] - q[0]) / l : 0, ny = wall ? (p[1] - q[1]) / l : -1, type = t[o + S.R_TYPE], off = !wall || type === S.EL_PANEL ? 0 : type === S.EL_SWITCH ? size * 1.25 : size * 1.15;
  return { x: p[0] + nx * off, y: p[1] + ny * off, nx, ny, px: p[0], py: p[1], wall, type };
}

/// Gentle arcs from box to box, as on an electrician's plan: two-way switches joined by a dashed one, the run to the panel an arrow.
function arcs(ctx, view, t, r, level, night, size) {
  const lift = o => t[HBStore.Find(t, t[o + S.LEVEL]) + S.LV_ELEV];
  for (const k of r.links) {
    const oa = HBStore.Find(t, k.a), ob = HBStore.Find(t, k.b); if (oa < 0 || ob < 0) continue; const la = t[oa + S.LEVEL] === level, lb = t[ob + S.LEVEL] === level; if (!lb && !(la && !k.home)) continue;
    const a = spot(view, t, oa, size), b = spot(view, t, ob, size); ctx.globalAlpha = faded(k.no); ctx.strokeStyle = ctx.fillStyle = colour(k.no, night); ctx.lineWidth = lit() === k.no ? 2.4 : 1.5; ctx.setLineDash(k.two ? [6, 4] : []);
    if (k.home || !la || !lb) { arrow(ctx, k.home || !la ? b : a, k.home || !la ? a : b, k, size, k.home && la, night, lift(la ? ob : oa) > lift(la ? oa : ob)); continue; }
    const dx = b.x - a.x, dy = b.y - a.y, l = Math.hypot(dx, dy) || 1; let ox = -dy / l, oy = dx / l; if (oy < 0 || (oy === 0 && ox < 0)) { ox = -ox; oy = -oy; } // always bulging the same way, so neighbours do not cross
    const away = (a.wall ? a.nx * ox + a.ny * oy : 0) + (b.wall ? b.nx * ox + b.ny * oy : 0); if (away < -0.1) { ox = -ox; oy = -oy; } // into the room, not into the wall
    const bow = Math.min(46, l * 0.16 + 4); ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.quadraticCurveTo((a.x + b.x) / 2 + ox * bow * 2, (a.y + b.y) / 2 + oy * bow * 2, b.x, b.y); ctx.stroke();
  }
  ctx.setLineDash([]); ctx.globalAlpha = 1;
}
/// From a box towards something that is far off (the panel) or on another storey, with the number of the circuit.
function arrow(ctx, from, to, k, size, near, night, up) {
  let dx = to.x - from.x, dy = to.y - from.y; const far = Math.hypot(dx, dy) || 1; dx /= far; dy /= far; if (from.wall) { dx += from.nx * 1.1; dy += from.ny * 1.1; const n = Math.hypot(dx, dy) || 1; dx /= n; dy /= n; }
  const l = near ? Math.min(far * 0.8, size * 4.2) : size * 4.2; if (l < size * 1.6) return; const x = from.x + dx * l, y = from.y + dy * l, s = size * 0.95;
  ctx.beginPath(); ctx.moveTo(from.x, from.y); ctx.lineTo(x - dx * s, y - dy * s); ctx.stroke(); ctx.setLineDash([]); ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x - dx * s * 1.5 - dy * s * 0.6, y - dy * s * 1.5 + dx * s * 0.6); ctx.lineTo(x - dx * s * 1.5 + dy * s * 0.6, y - dy * s * 1.5 - dx * s * 0.6); ctx.fill();
  text(ctx, k.home ? String(k.no) : `${k.no} ${up ? 'up' : 'down'}`, x + dx * s * 0.9, y + dy * s * 0.9, Math.max(10, size * 1.15), dx, night);
}
function text(ctx, s, x, y, px, dx, night, weight = 600) { ctx.font = `${weight} ${px}px ${css('--letter') || 'system-ui'}`; ctx.textAlign = dx > 0.35 ? 'left' : dx < -0.35 ? 'right' : 'center'; ctx.textBaseline = 'middle'; const c = ctx.fillStyle; ctx.lineWidth = 3; ctx.strokeStyle = night ? '#10201cd0' : '#ffffffe0'; ctx.strokeText(s, x, y); ctx.fillStyle = c; ctx.fillText(s, x, y); }

/// Outlets a circle with two lines from the wall, switches an S, ceiling lights a circle with rays, the panel a filled bar.
function signs(ctx, view, t, r, level, night, size, ink, paper) {
  const small = Math.max(8, size * 0.95), tell = size > 4.9; const warned = new Set(r.warnings.filter(q => q.id).map(q => q.id));
  each(t, S.K_ELECTRICAL, o => {
    if (isLine(t, o) || t[o + S.LEVEL] !== level) return; const id = t[o], d = r.devices.get(id), no = d?.circuit ?? -1, p = spot(view, t, o, size), type = p.type; ctx.globalAlpha = type === S.EL_PANEL ? 1 : faded(no); const c = no < 0 ? css('--bad') || '#b3261e' : colour(no, night); ctx.strokeStyle = c; ctx.fillStyle = paper; ctx.lineWidth = Math.max(1.3, size * 0.2); const big = lit() >= 0 && lit() === no ? 1.12 : 1, R = size * 0.82 * big;
    if (type === S.EL_PANEL) { const tx = -p.ny, ty = p.nx, L = Math.max(9, 200 * view.scale), H = Math.max(4.5, 60 * view.scale); ctx.fillStyle = ink; ctx.beginPath(); for (const [i, j] of [[-1, 0], [1, 0], [1, 1], [-1, 1]]) ctx.lineTo(p.px + tx * L * i + p.nx * H * j, p.py + ty * L * i + p.ny * H * j); ctx.closePath(); ctx.fill(); if (tell) text(ctx, 'PANEL', p.px + p.nx * (H + 9), p.py + p.ny * (H + 9), small, p.nx, night, 700); return; }
    if (type === S.EL_LIGHT) {
      ctx.beginPath(); ctx.arc(p.x, p.y, R, 0, 7); ctx.fill(); ctx.stroke(); ctx.beginPath(); for (let k = 0; k < 4; k++) { const u = Math.PI / 4 + k * Math.PI / 2, x = Math.cos(u), y = Math.sin(u); ctx.moveTo(p.x + x * R, p.y + y * R); ctx.lineTo(p.x + x * R * 1.6, p.y + y * R * 1.6); } ctx.stroke(); ctx.beginPath(); ctx.arc(p.x, p.y, R * 0.22, 0, 7); ctx.fillStyle = c; ctx.fill();
      if (p.wall) { ctx.beginPath(); ctx.moveTo(p.px, p.py); ctx.lineTo(p.x - p.nx * R, p.y - p.ny * R); ctx.stroke(); }
    } else if (type === S.EL_SWITCH) {
      const two = W.TwoWay(t, o), more = two && r.links.filter(l => l.two && (l.a === id || l.b === id)).length > 1; ctx.fillStyle = c; ctx.beginPath(); ctx.moveTo(p.px, p.py); ctx.lineTo(p.x - p.nx * size * 0.7, p.y - p.ny * size * 0.7); ctx.stroke(); text(ctx, 'S', p.x, p.y, size * 1.75 * big, 0, night, 700); ctx.fillStyle = c; if (two) text(ctx, more ? '4' : '3', p.x + size * 0.85, p.y + size * 0.62, Math.max(7.5, size * 0.95), 0, night, 700);
    } else {
      const wide = R * 0.42, tx = -p.ny, ty = p.nx, own = d && d.piece >= 0 && W.Takes(d.piece, d.style) >= 600, strong = own && W.Volts(d.piece, d.style) === 240; ctx.beginPath(); ctx.arc(p.x, p.y, R, 0, 7); ctx.fillStyle = strong ? c : paper; ctx.fill(); ctx.stroke();
      // the two lines run from the wall through the circle; an outlet for one appliance has a third
      ctx.beginPath(); for (const k of strong ? [-1, 0, 1] : [-1, 1]) { const x = tx * wide * k, y = ty * wide * k; ctx.moveTo(p.px + x, p.py + y); ctx.lineTo(p.x + x + p.nx * R * (strong ? -1 : 0.9), p.y + y + p.ny * R * (strong ? -1 : 0.9)); } ctx.stroke();
      if (tell) { const s = [d?.gfci && 'GFCI', own && W.PieceWord(d.piece)].filter(Boolean); ctx.fillStyle = c; if (s.length && (view.scale > 0.075 || lit() === no)) text(ctx, s.join(' '), p.x + p.nx * (R + 7), p.y + p.ny * (R + 7), Math.max(8.5, size * 0.85), p.nx, night, 500); else if (d?.gfci) text(ctx, 'G', p.x + p.nx * (R + 5.5), p.y + p.ny * (R + 5.5), Math.max(7.5, size * 0.8), 0, night, 600); }
    }
    if (warned.has(id)) { ctx.strokeStyle = css('--bad') || '#b3261e'; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.arc(p.x, p.y, size * 1.9, 0, 7); ctx.stroke(); }
  });
  ctx.globalAlpha = 1;
}

/// Pipes from above: drains broad and pale, vents dashed, hot and cold side by side. A dot where one goes up or down.
function pipes(ctx, view, t, level, night, paper) {
  const base = lit() >= 0 && ui.wires ? 0.3 : 1; for (const type of [S.PL_DRAIN, S.PL_VENT, S.PL_COLD, S.PL_HOT]) {
    const up = []; ctx.strokeStyle = ctx.fillStyle = PIPES[type][night ? 2 : 1];
    each(t, S.K_PLUMBING, o => {
      if (t[o + S.R_TYPE] !== type || t[o + S.LEVEL] !== level) return; const a = view.toScreen(t[o + S.X0], t[o + S.Y0]), b = view.toScreen(t[o + S.R_X1], t[o + S.R_Y1]), l = Math.hypot(b[0] - a[0], b[1] - a[1]), thick = t[o + S.R_SIZE];
      if (l < 2) { up.push([a[0], a[1], thick]); return; }
      const flip = a[0] > b[0] + 0.5 || (Math.abs(a[0] - b[0]) <= 0.5 && a[1] > b[1]) ? -1 : 1, by = (type === S.PL_COLD ? 2.2 : type === S.PL_HOT ? -2.2 : 0) * flip, nx = -(b[1] - a[1]) / l * by, ny = (b[0] - a[0]) / l * by;
      ctx.globalAlpha = base * (type === S.PL_DRAIN ? 0.45 : 1); ctx.lineWidth = type === S.PL_DRAIN ? Math.max(7, thick * view.scale) : type === S.PL_VENT ? 1.6 : thick > 20 ? 2.4 : 1.6; ctx.setLineDash(type === S.PL_VENT ? [5, 4] : []); ctx.beginPath(); ctx.moveTo(a[0] + nx, a[1] + ny); ctx.lineTo(b[0] + nx, b[1] + ny); ctx.stroke();
      if (type === S.PL_DRAIN && l > 46) { const u = (b[0] - a[0]) / l, v = (b[1] - a[1]) / l, x = (a[0] + b[0]) / 2, y = (a[1] + b[1]) / 2; ctx.globalAlpha = base * 0.9; ctx.beginPath(); ctx.moveTo(x + u * 5, y + v * 5); ctx.lineTo(x - u * 4 - v * 4, y - v * 4 + u * 4); ctx.lineTo(x - u * 4 + v * 4, y - v * 4 - u * 4); ctx.fill(); } // the way it falls
    });
    ctx.setLineDash([]); ctx.globalAlpha = base; for (const [x, y, thick] of up) { ctx.beginPath(); ctx.arc(x, y, Math.max(2.6, thick * view.scale * 0.6), 0, 7); ctx.lineWidth = 1.5; if (type === S.PL_VENT) { ctx.save(); ctx.fillStyle = paper; ctx.fill(); ctx.restore(); ctx.stroke(); } else ctx.fill(); }
  }
  ctx.globalAlpha = 1;
}

// ---------- the panel ----------
const el = (tag, attrs, ...kids) => { const [name, ...cls] = tag.split('.'), e = document.createElement(name); if (cls.length) e.className = cls.join(' '); for (const [k, v] of Object.entries(attrs ?? {})) if (k.startsWith('on')) e[k] = v; else if (k === 'style') e.style.cssText = v; else if (v !== undefined && v !== false) e.setAttribute(k, v === true ? '' : v); e.append(...kids.flat().filter(k => k !== null && k !== undefined && k !== false)); return e; };
const many = (n, one, more = one + 's') => `${n} ${n === 1 ? one : more}`, metric = () => store.units === 'm', length = mm => metric() ? `${mm < 9950 ? (mm / 1000).toFixed(1) : Math.round(mm / 1000)} m` : `${Math.round(mm / 304.8)} ft`;
const STYLE = `.wi{display:grid;gap:16px;font-size:13px}.wi section{min-width:0}.wi h3{margin:0 0 6px}.wi .row{display:flex;flex-wrap:wrap;gap:6px}.wi .row>button{flex:1 1 auto}.wi .was{margin:8px 0 0;color:var(--soft)}.wi .was b{color:var(--ink)}
.wi .pick{display:inline-flex;border:1px solid var(--line);border-radius:6px;padding:2px;gap:2px}.wi .pick button{padding:3px 9px;border-radius:4px;border:0;background:none;color:inherit;font:inherit}.wi .pick button[aria-pressed=true]{background:var(--select-bg,var(--grid));color:var(--select);font-weight:600}
.wi table{width:100%;border-collapse:collapse;font-variant-numeric:tabular-nums}.wi th{font-weight:500;color:var(--soft);text-align:right;padding:2px 0 4px 6px;font-size:12px}.wi th:nth-child(-n+2),.wi td:nth-child(-n+2){text-align:left}.wi td{padding:4px 0 4px 6px;text-align:right;border-top:1px solid var(--line);vertical-align:top;white-space:nowrap}.wi td:nth-child(2){white-space:normal;line-height:1.3}.wi th:first-child,.wi td:first-child{padding-left:4px}
.wi tbody tr{cursor:pointer}.wi tbody tr:hover,.wi tr[aria-selected=true]{background:var(--hover,var(--grid))}.wi tbody tr:focus-visible{outline:2px solid var(--select);outline-offset:-2px}.wi tr[aria-selected=true] td:first-child{box-shadow:inset 3px 0 var(--select)}.wi td small{display:block;color:var(--soft);font-size:12px}.wi .no{display:inline-block;min-width:22px;text-align:center;border-radius:4px;color:var(--floor);font-weight:600;padding:0 3px;line-height:18px}
.wi .bar{display:block;height:4px;border-radius:2px;background:var(--grid);margin-top:4px;min-width:40px;overflow:hidden}.wi .bar i{display:block;height:100%;background:var(--soft)}.wi .bar.hot i{background:var(--bad)}.wi ul{margin:0;padding:0;list-style:none}.wi .warn button{display:block;width:100%;text-align:left;padding:5px 8px;border:0;border-left:3px solid var(--bad);background:none;color:inherit;font:inherit;border-radius:0 4px 4px 0;margin-bottom:3px;cursor:pointer}.wi .warn button:hover{background:var(--hover,var(--grid))}.wi .warn button.mild{border-color:var(--soft)}
.wi .plain li{display:flex;justify-content:space-between;gap:10px;padding:2px 0}.wi .plain li>span:last-child{color:var(--soft);text-align:right}.wi p{margin:0}.wi .soft{color:var(--soft);font-size:12.5px}.wi .key{display:flex;flex-wrap:wrap;gap:2px 12px;margin-top:8px;color:var(--soft);font-size:12px}.wi .key span{white-space:nowrap}.wi .key i{display:inline-block;width:14px;height:0;border-top:3px solid;vertical-align:middle;margin-right:4px}`;
const again = () => emit('view');

function panel(box, r) {
  look = null; const m = r.m, night = dark(), some = r.circuits.length || W.DeviceCount(m) > 0, piped = m[W.COLD_PIPE] + m[W.HOT_PIPE] + m[W.DRAIN_PIPE] > 0, root = el('div.wi'); if (ui.pinned >= 0 && !r.circuits.some(c => c.no === ui.pinned)) ui.pinned = -1; ui.hover = -1;
  const press = (what, clear) => { const q = applyServices(what, clear); if (!q.ok) { ui.last = { bad: q.text }; paintLast(); return; } if (!clear) { if (what === V.ELECTRIC) ui.wires = true; else ui.pipes = true; } ui.mark = null; ui.last = { what, clear, before: q.before, after: q.after }; paintLast(); };
  const last = el('p.was', { role: 'status' }), paintLast = () => { last.replaceChildren(...lastText()); last.hidden = !last.childNodes.length; };
  root.append(el('style', null, STYLE), el('section', null, el('div.row', null, el('button.primary', { type: 'button', onclick: () => press(V.ELECTRIC) }, 'Optimise wiring'), el('button.quiet', { type: 'button', onclick: () => press(V.PLUMBING) }, 'Optimise pipes'), (some || piped) && el('button.quiet', { type: 'button', title: 'Takes out what was drawn for you. What you placed by hand stays.', onclick: () => { if (some) press(V.ELECTRIC, true); if (piped) press(V.PLUMBING, true); } }, 'Take out')), last)); paintLast();
  if (!some && !piped) { root.append(el('p.soft', null, 'Nothing is drawn yet. Optimise wiring places outlets, switches, lights and a panel, and joins them with as little cable as it can. Pipes need a sink, toilet, shower or bath first.')); box.append(root); return; }

  // what to show
  const pick = (items, now, set) => { const s = el('span.pick', { role: 'group' }), paint = () => { [...s.children].forEach((b, i) => b.setAttribute('aria-pressed', String(now(items[i][0])))); }; s.append(...items.map(([k, label]) => el('button', { type: 'button', onclick: () => { set(k); paint(); key(); again(); } }, label))); paint(); return s; };
  const legend = el('div.key'), key = () => legend.replaceChildren(...(ui.pipes && piped ? Object.values(PIPES).map(([name, day, late]) => el('span', null, el('i', { style: `color:${night ? late : day}` }), name)) : []), ...(ui.wires && ui.look === SIGNS && some ? [el('span', null, 'S\u2083 one light, two switches'), el('span', null, 'G shuts off near water (GFCI)')] : []));
  root.append(el('section', null, el('div.row', null, pick([['wires', 'Wiring'], ['pipes', 'Pipes']], k => ui[k], k => { ui[k] = !ui[k]; if (!ui.wires && !ui.pipes) ui[k === 'wires' ? 'pipes' : 'wires'] = true; }), pick([[SIGNS, 'Signs'], [ROUTES, 'Real routes']], k => ui.look === k, k => { ui.look = k; })), legend)); key();

  if (r.warnings.length) {
    const point = q => { ui.mark = null; if (q.level) goLevel(q.level); if (q.id) select(q.id); else if (q.level) { select([]); ui.mark = q; } else if (q.value >= 0 && [W.OVERLOAD, W.LONG_RUN, W.MANY].includes(q.code)) pin(q.value); again(); };
    root.append(el('section', null, el('h3', null, r.warnings.length === 1 ? 'One thing to look at' : `${r.warnings.length} things to look at`), el('ul.warn', null, r.warnings.slice(0, 40).map(q => el('li', null, el(`button${[W.SLOW_HOT, W.LONG_RUN, W.MANY].includes(q.code) ? '.mild' : ''}`, { type: 'button', onclick: () => point(q) }, q.text)))), r.warnings.length > 40 && el('p.soft', null, `and ${r.warnings.length - 40} more`)));
  } else if (some) root.append(el('p.soft', null, 'Every room has light, a switch and enough outlets, and every box has its cable.'));

  const rows = new Map(), paintRows = () => { for (const [no, tr] of rows) tr.setAttribute('aria-selected', String(ui.pinned === no)); }, pin = no => { ui.pinned = ui.pinned === no ? -1 : no; ui.wires = true; const d = ui.pinned < 0 ? [] : [...r.devices].filter(q => q[1].circuit === no).map(q => HBStore.Find(store.table, q[0])).filter(o => o >= 0 && store.table[o + S.R_TYPE] !== S.EL_SWITCH); if (d.length && !d.some(o => store.table[o + S.LEVEL] === store.level)) goLevel(store.table[d[0] + S.LEVEL]); paintRows(); rows.get(no)?.scrollIntoView({ block: 'nearest' }); again(); };
  if (r.circuits.length) {
    const tr = c => { const e = el('tr', { tabindex: 0, 'aria-selected': 'false', title: `${c.va} VA of ${c.breaker * c.volts}. ${c.gauge} AWG wire, ${c.drop.toFixed(1)} % voltage drop. First box after ${length(c.home)}.${c.splices ? ` The cable passes a box and comes back ${many(c.splices, 'time')}.` : ''}`, onmouseenter: () => { ui.hover = c.no; again(); }, onmouseleave: () => { ui.hover = -1; again(); }, onclick: () => pin(c.no), onkeydown: k => { if (k.key === 'Enter' || k.key === ' ') { k.preventDefault(); pin(c.no); } } }, el('td', null, el('span.no', { style: `background:${colour(c.no, night)}` }, String(c.no))), el('td', null, c.name[0].toUpperCase() + c.name.slice(1), (c.afci || c.gfci) && el('small', null, [c.afci && 'AFCI', c.gfci && 'GFCI'].filter(Boolean).join(', '))), el('td', null, `${c.breaker} A`, el('small', null, `${c.volts} V`)), el('td', null, `${c.load} %`, el(`span.bar${c.load > 100 ? '.hot' : ''}`, null, el('i', { style: `width:${Math.min(100, c.load)}%` }))), el('td', null, length(c.cable))); rows.set(c.no, e); return e; };
    root.append(el('section', null, el('h3', null, 'Panel schedule'), el('table', null, el('thead', null, el('tr', null, ['No.', 'For', 'Breaker', 'Load', 'Cable'].map(h => el('th', { scope: 'col' }, h)))), el('tbody', null, r.circuits.map(tr))), m[W.HOUSE_VA] > 0 && el('p.soft', { style: 'margin-top:8px' }, `The whole house: about ${(m[W.HOUSE_VA] / 1000).toFixed(1)} kVA, so a ${m[W.SERVICE_A]} A service.`))); paintRows();
  }
  root.append(material(r));
  if (r.taps.length) root.append(el('section', null, el('h3', null, 'Hot water arrives after'), el('ul.plain', null, [...r.taps].sort((a, b) => b.wait - a.wait).slice(0, 6).map(q => { const o = HBStore.Find(store.table, q.id), type = o < 0 ? '' : S.EnumNames(S.K_FURNITURE, S.U_TYPE).split(',')[store.table[o + S.U_TYPE]]; return el('li', null, el('button.link', { type: 'button', style: 'background:none;border:0;padding:0;font:inherit;color:var(--select);cursor:pointer', onclick: () => { goLevel(store.table[o + S.LEVEL]); select(q.id); } }, type), el('span', null, `${Math.round(q.wait)} s, ${length(q.pipe)}`)); }))));
  root.append(el('p.soft', null, 'Rough figures and usual US habits, to learn from. Not an electrical or plumbing design: ask a professional before building.')); box.append(root);
}
function lastText() {
  const q = ui.last; if (!q) return []; if (q.bad) return [el('span', { style: 'color:var(--bad)' }, q.bad)]; if (q.clear) return ['Taken out. What you placed by hand stays.'];
  const wires = q.what === V.ELECTRIC, a = wires ? q.before.cable : q.before.pipe, b = wires ? q.after.cable : q.after.pipe, word = wires ? 'Cable' : 'Pipe', less = Math.round((1 - b / Math.max(1, a)) * 100); if (!a) return [`${word}: `, el('b', null, length(b)), '.'];
  return [`${word}: ${length(a)} before, `, el('b', null, `${length(b)} now`), a - b > 500 ? `, ${less < 1 ? 'a little' : less + ' %'} less.` : b - a > 500 ? '. More, because the new one serves more or splits it over more circuits.' : '. It could not get shorter this way.'];
}

/// What one would buy, roughly: cable with 15 % over for slack and waste, the rest counted.
function material(r) {
  const m = r.m, cable = new Map(), breakers = new Map(), add = (map, k, n) => map.set(k, (map.get(k) ?? 0) + n);
  for (const c of r.circuits) { const own = r.links.filter(l => l.no === c.no && l.two).reduce((a, l) => a + l.way, 0), wires = c.volts === 240 && c.breaker !== 30 || c.breaker === 30 && /dryer/.test(c.name) ? 3 : 2; add(cable, `${c.gauge}/${wires}`, Math.max(0, c.cable - own)); if (own) add(cable, `${c.gauge}/3`, own); add(breakers, `${c.breaker} A${c.volts === 240 ? ' double' : ''}${c.afci ? ' AFCI' : ''}`, 1); }
  const li = (a, b) => el('li', null, el('span', null, a), el('span', null, b)), out = [...cable].filter(([, l]) => l > 0).sort((a, b) => parseInt(b[0]) - parseInt(a[0]) || (a[0] < b[0] ? -1 : 1)).map(([k, l]) => li(`Cable ${k}`, length(l * 1.15)));
  if (breakers.size) out.push(...[...breakers].sort((a, b) => parseInt(a[0]) - parseInt(b[0])).map(([k, n]) => li(`Breaker ${k}`, `${n}`)));
  if (m[W.OUTLETS]) out.push(li('Outlets', `${m[W.OUTLETS]}, ${m[W.GFCI]} with GFCI`)); if (m[W.SWITCHES]) { let two = 0; each(store.table, S.K_ELECTRICAL, o => { if (W.TwoWay(store.table, o)) two++; }); out.push(li('Switches', two ? `${m[W.SWITCHES]}, ${two} of them 3-way` : `${m[W.SWITCHES]}`)); } if (m[W.LIGHTS]) out.push(li('Lights', `${m[W.LIGHTS]}`)); if (m[W.BOXES]) out.push(li('Boxes', `${m[W.BOXES]}`));
  for (const [k, name] of [[W.COLD_PIPE, 'Cold pipe'], [W.HOT_PIPE, 'Hot pipe'], [W.DRAIN_PIPE, 'Drain pipe'], [W.VENT_PIPE, 'Vent pipe']]) if (m[k]) out.push(li(name, length(m[k] * 1.1)));
  return el('section', null, el('h3', null, 'Material, roughly'), el('ul.plain', null, out), el('p.soft', { style: 'margin-top:6px' }, 'Cable with 15 % over, pipe with 10 %.'));
}

// ---------- in 3D ----------
/// The lines as thin tubes, seen through the walls: one instanced mesh for each colour.
function draw3d(THREE, group, r) {
  const t = store.table, by = new Map(), lift = new Map(); each(t, S.K_LEVEL, o => lift.set(t[o], t[o + S.LV_ELEV]));
  const add = (o, key, colour, radius) => { const z = lift.get(t[o + S.LEVEL]) ?? 0, a = new THREE.Vector3(t[o + S.X0], t[o + S.R_Z0] + z, -t[o + S.Y0]).divideScalar(1000), b = new THREE.Vector3(t[o + S.R_X1], t[o + S.R_Z1] + z, -t[o + S.R_Y1]).divideScalar(1000); if (!by.has(key)) by.set(key, { colour, radius, rows: [] }); if (a.distanceTo(b) > 0.001) by.get(key).rows.push([a, b]); };
  if (ui.wires) each(t, S.K_ELECTRICAL, o => { if (isLine(t, o)) add(o, 'c' + t[o + S.R_SIZE], colour(t[o + S.R_SIZE], false), 0.009); });
  if (ui.pipes) each(t, S.K_PLUMBING, o => { const p = t[o + S.R_TYPE]; add(o, `p${p}.${t[o + S.R_SIZE]}`, PIPES[p][1], Math.max(0.011, t[o + S.R_SIZE] / 2000)); });
  const up = new THREE.Vector3(0, 1, 0), M = new THREE.Matrix4(), q = new THREE.Quaternion(), d = new THREE.Vector3(), mid = new THREE.Vector3();
  for (const { colour: c, radius, rows } of by.values()) {
    if (!rows.length) continue; const mesh = new THREE.InstancedMesh(new THREE.CylinderGeometry(radius, radius, 1, 8), new THREE.MeshBasicMaterial({ color: new THREE.Color(c.replace(/hsl\((\S+) (\S+) (\S+)\)/, 'hsl($1, $2, $3)')), depthTest: false, transparent: true, opacity: 0.92 }), rows.length); mesh.renderOrder = 20; mesh.frustumCulled = false;
    rows.forEach(([a, b], i) => { d.subVectors(b, a); const l = d.length(); q.setFromUnitVectors(up, d.divideScalar(l)); mid.addVectors(a, b).multiplyScalar(0.5); M.compose(mid, q, new THREE.Vector3(1, l + radius, 1)); mesh.setMatrixAt(i, M); }); group.add(mesh);
  }
}

// over: painted on top of walls and furniture, in place of the plan's own wiring and pipes layers; the pipes are inside the walls
export default { id: 'wiring', title: 'Wiring and pipes', about: 'Outlets, switches, lights and pipes: where they run and what they add up to.', animate: false, over: true, run, draw, panel, draw3d };
