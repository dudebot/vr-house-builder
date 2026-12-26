// The feng shui overlay: where qi comes in, how it goes through the rooms, where it stays and where it leaves.
// The numbers come from Core (HBTopo, by way of topo.js). This file only draws them: inside a room it works out a smooth
// stream that agrees with what goes through every opening, so the lines on the plan are the numbers in the panel.
import * as K from '../../kernel.js';
import { store, select, goLevel, emit, list, along, levels as levelList } from '../store.js';
import { runHouse } from './topo.js';
const { HBSchema: S, HBStore, HBGeom, HBFlow: F, HBAdvice: A, HBTopo: T } = K;

// ---------- colours ----------
const RAMP = [[0, 126, 116, 158], [0.25, 118, 146, 194], [0.5, 84, 176, 188], [0.75, 110, 200, 150], [1, 240, 208, 104]]; // weak to strong
const ramp = u => { const x = Math.max(0, Math.min(1, u)); let i = 1; while (i < RAMP.length - 1 && RAMP[i][0] < x) i++; const a = RAMP[i - 1], b = RAMP[i], k = (x - a[0]) / (b[0] - a[0]); return [1, 2, 3].map(j => Math.round(a[j] + (b[j] - a[j]) * k)); };
const css = (c, a = 1) => `rgba(${c.join()},${a})`, FULL = 0.72; // the strength that gets the last colour
const IN = '#b07c08', INSIDE = '#127a78', OUT = '#d2481f', SEV = ['', '#c9a400', '#e0720c', '#cf1f3c'];
const ROLES = { [T.CUT_OFF]: ['#6f6f78', '\u2715'], [T.GATHERING]: ['#2f78a8', 'dot'], [T.STAGNANT]: ['#7a5aa6', '\u2248'], [T.PASS_THROUGH]: ['#127a78', '\u2192'], [T.LOOP]: ['#2f8f58', '\u21BB'], [T.LEAKING]: ['#d2481f', '\u2197'] };
const pc = v => { const n = v * 100; return n > 0 && n < 1 ? '<1%' : Math.round(n) + '%'; };

// ---------- names ----------
const USES = S.EnumNames(S.K_ROOM, S.T_USE).split(','), cap = s => s[0].toUpperCase() + s.slice(1);
/// What an untagged room is, by what stands in it.
const TELLS = [[S.FU_SOFA, 'Living room'], [S.FU_SECTIONAL, 'Living room'], [S.FU_DESK, 'Study'], [S.FU_WASHER, 'Utility room'], [S.FU_WATER_HEATER, 'Utility room'], [S.FU_FURNACE, 'Utility room'], [S.FU_CAR, 'Garage'], [S.FU_TABLE, 'Dining room']];
function guess(r, n) { const f = r.on.get(n.level), has = new Set(list(S.K_FURNITURE, n.level).filter(u => F.RoomAt(f.m, f.f, f.pull, u.x, u.y) === n.room).map(u => u.type)); return TELLS.find(([t]) => has.has(t))?.[1]; }
function nameRooms(r) {
  const seen = {}, tags = list(S.K_ROOM, 0);
  for (const n of r.nodes) {
    const f = r.on.get(n.level), tag = tags.find(q => q.level === n.level && q.use > 0 && F.RoomAt(f.m, f.f, f.pull, q.x, q.y) === n.room);
    n.name = tag ? cap(USES[tag.use]) : n.uses & 1 ? 'Bathroom' : n.uses & 4 ? 'Kitchen' : n.uses & 2 ? 'Bedroom' : guess(r, n) ?? (n.flags & T.NF_ENTRANCE ? 'Entrance' : n.area < 4 ? 'Closet' : 'Room');
    seen[n.name] = (seen[n.name] ?? 0) + 1; n.no = seen[n.name];
  }
  for (const n of r.nodes) if (seen[n.name] > 1) n.name += ' ' + n.no;
}

// ---------- the stream inside the rooms ----------

/// For one floor: strength per cell, and what goes over every edge between two cells (right of it: u, above it: v), as shares of all qi per metre.
function makeField(r, level) {
  const w = r.on.get(level), m = w.m, nx = m[F.NX], ny = m[F.NY], size = m[F.SIZE], n = nx * ny, room = new Int32Array(n), node = new Int32Array(n), closed = new Uint8Array(n);
  const o = { level, nx, ny, size, ox: m[F.OX], oy: m[F.OY], room, node, closed, u: new Float64Array(n), v: new Float64Array(n), s: new Float64Array(n), gates: [], right: w.right, up: w.up, n };
  if (!n) return o; const top = Math.max(1e-9, r.q[T.Q_TOP]);
  for (let i = 0; i < n; i++) { if (w.cls[i] === F.C_OUT && !(w.fix[i] < -1)) continue; room[i] = F.RoomOf(w.pull, i); node[i] = T.NodeOf(r.g, level, room[i]); closed[i] = w.fix[i] < -1 ? 1 : 0; if (node[i]) o.s[i] = r.nodes[node[i] - 1].strength; }
  const cell = (x, y) => F.CellAt(m, x, y), src = new Float64Array(n), here = r.nodes.filter(q => q.level === level);
  const near = (i0, want) => { if (i0 >= 0 && node[i0] === want && !closed[i0]) return i0; let best = -1, far = 1e9; const x0 = i0 % nx, y0 = i0 / nx | 0; for (let i = 0; i < n; i++) if (node[i] === want && !closed[i]) { const d = (i % nx - x0) ** 2 + ((i / nx | 0) - y0) ** 2; if (d < far) { far = d; best = i; } } return far < 40 ? best : -1; };
  // the cells just inside an opening or at a stair or drain
  const spots = (x, y, tx, ty, width, want) => { const out = new Set(), k = Math.max(1, Math.round(width / size)); for (let j = 0; j < k; j++) { const a = ((j + 0.5) / k - 0.5) * width * 0.9, c = near(cell(x + tx * a, y + ty * a), want); if (c >= 0) out.add(c); } return [...out]; };
  const add = (cells, v) => { for (const c of cells) src[c] += v / cells.length; };
  for (const e of r.edges) {
    if (e.kind === T.INNER) {
      if (e.level !== level) continue; const reach = e.width / 2 + size * 0.8, faces = [];
      for (let i = 0; i < n; i++) for (const up of [0, 1]) {
        const j = i + (up ? nx : 1); if ((up ? w.up : w.right)[i] !== 0.5 || node[i] === node[j] || !(node[i] === e.a && node[j] === e.b || node[i] === e.b && node[j] === e.a)) continue;
        const x = o.ox + (i % nx + (up ? 0.5 : 1)) * size, y = o.oy + ((i / nx | 0) + (up ? 1 : 0.5)) * size; if (Math.hypot(x - e.x, y - e.y) <= reach) faces.push([i, j, up]);
      }
      const free = faces.filter(([i, j]) => !closed[i] && !closed[j]), use = free.length ? free : faces;
      for (const [i, j, up] of use) { const v = e.flow / use.length * (node[i] === e.a ? 1 : -1); (up ? o.v : o.u)[i] = v; src[i] -= v; src[j] += v; }
    } else if (e.kind === T.STAIR) {
      if (!e.a || !e.b) continue; const foot = r.nodes[e.a - 1].level === level, head = r.nodes[e.b - 1].level === level; if (!foot && !head) continue;
      const x = foot ? e.x - e.nx * size : e.x1 + e.nx * size, y = foot ? e.y - e.ny * size : e.y1 + e.ny * size, cells = spots(x, y, -e.ny, e.nx, e.width, foot ? e.a : e.b), v = foot ? -e.flow : e.flow; add(cells, v);
      // on the shown floor qi comes off the stair or climbs onto it
      const d = foot ? 1 : -1; o.gates.push({ e, cells, v, x, y, dx: e.nx * (v < 0 ? d : -d), dy: e.ny * (v < 0 ? d : -d), long: 1500 });
    } else {
      if (e.level !== level) continue; const want = e.a || e.b, s = e.a ? -1 : 1, off = e.half + size * 0.6, cells = e.kind >= T.DRAIN ? spots(e.x, e.y, 0, 0, 0, want) : spots(e.x + e.nx * off * s, e.y + e.ny * off * s, -e.ny, e.nx, e.width, want), v = e.a ? -e.flow : e.flow;
      add(cells, v); o.gates.push({ e, cells, v, x: e.x, y: e.y, dx: e.nx, dy: e.ny, long: 1100 });
    }
  }
  for (const q of here) if (q.role !== T.CUT_OFF) fill(o, w, q, src);
  // let the strength run together through open doors, never through a wall
  for (let k = 0; k < 60; k++) { const was = o.s.slice(); for (let i = nx; i < n - nx; i++) { if (!node[i]) continue; let sum = was[i] * 2, c = 2; if (w.right[i] > 0 && node[i + 1]) { sum += was[i + 1]; c++; } if (w.up[i] > 0 && node[i + nx]) { sum += was[i + nx]; c++; } if (w.right[i - 1] > 0 && node[i - 1]) { sum += was[i - 1]; c++; } if (w.up[i - nx] > 0 && node[i - nx]) { sum += was[i - nx]; c++; } o.s[i] = sum / c; } }
  o.top = top; return o;
}

/// One room: a stream from where qi comes in to where it leaves, some settling everywhere, and a slow turn round the room.
function fill(o, w, q, src) {
  const { nx, u, v, node, closed } = o, cells = [], seen = new Set();
  const linked = (i, j, k) => !closed[j] && node[j] === q.n && k > 0, nb = i => [[i + 1, w.right[i]], [i + nx, w.up[i]], [i - 1, w.right[i - 1]], [i - nx, w.up[i - nx]]];
  for (let i = 0; i < o.n; i++) if (node[i] === q.n && src[i]) { cells.push(i); seen.add(i); }
  for (let k = 0; k < cells.length; k++) for (const [j, g] of nb(cells[k])) if (linked(cells[k], j, g) && !seen.has(j)) { seen.add(j); cells.push(j); }
  if (cells.length < 2) return; const ease = i => w.fix[i] < 0 ? 0.3 : 1; // over low furniture it goes less easily
  const sum = cells.reduce((a, i) => a + src[i], 0) / cells.length, p = new Float64Array(o.n), rows = cells.map(i => { const l = nb(i).filter(([j, g]) => linked(i, j, g) && seen.has(j)).map(([j]) => [j, Math.min(ease(i), ease(j))]); return [i, l, l.reduce((a, x) => a + x[1], 0), src[i] - sum]; });
  for (let k = 0; k < 500; k++) { let most = 0; for (const [i, l, c, b] of rows) { if (!c) continue; let a = b; for (const [j, g] of l) a += g * p[j]; const d = (a / c - p[i]) * 1.8; p[i] += d; if (Math.abs(d) > most) most = Math.abs(d); } if (most < 1e-7) break; }
  for (const [i, l] of rows) for (const [j, g] of l) if (j === i + 1) u[i] = g * (p[i] - p[j]); else if (j === i + nx) v[i] = g * (p[i] - p[j]);
  // the turn: a hill over the room that is flat at the walls; its slopes, turned a quarter, go round and never through anything
  const hill = new Float64Array(o.n), inner = cells.filter(i => { const a = i + 1, b = i + nx, c = b + 1; return seen.has(a) && seen.has(b) && seen.has(c) && w.right[i] > 0 && w.up[i] > 0 && w.right[b] > 0 && w.up[a] > 0 && w.fix[i] >= -1; });
  for (let k = 0; k < 200; k++) { let most = 0; for (const i of inner) { const d = ((hill[i - 1] + hill[i + 1] + hill[i - nx] + hill[i + nx] + 1) / 4 - hill[i]) * 1.7; hill[i] += d; most = Math.max(most, Math.abs(d)); } if (most < 1e-4) break; }
  let steep = 0; for (const i of cells) steep = Math.max(steep, Math.abs(hill[i] - hill[i - nx])); if (!steep) return;
  const flow = Math.max(q.in, 0.004) / 4, much = q.role === T.GATHERING ? 0.7 : q.role === T.STAGNANT ? 0.35 : q.role === T.LOOP ? 0.3 : 0.18;
  // it keeps turning the way it came in: which side of the middle does it come in on?
  let side = 0; for (const i of cells) side += (u[i] * -((i / nx | 0) - (q.y - o.oy) / o.size + 0.5) + v[i] * (i % nx - (q.x - o.ox) / o.size + 0.5));
  const amp = flow * much / steep * (side < 0 ? -1 : 1);
  for (const i of cells) { if (seen.has(i + 1) && w.right[i] > 0) u[i] -= (hill[i] - hill[i - nx]) * amp; if (seen.has(i + nx) && w.up[i] > 0) v[i] += (hill[i] - hill[i - 1]) * amp; }
}

/// Direction and pace in mm a second at a place. Small streams are drawn faster than they are, or nothing would seem to move.
function windAt(o, x, y, out) {
  const { nx, ny } = o, a = (x - o.ox) / o.size, b = (y - o.oy) / o.size;
  const grid = (f, gx, gy) => { const ix = Math.floor(gx), iy = Math.floor(gy); if (ix < 0 || iy < 0 || ix >= nx - 1 || iy >= ny - 1) return 0; const s = gx - ix, t = gy - iy, i = iy * nx + ix; return (f[i] * (1 - s) + f[i + 1] * s) * (1 - t) + (f[i + nx] * (1 - s) + f[i + nx + 1] * s) * t; };
  const u = grid(o.u, a - 1, b - 0.5), v = grid(o.v, a - 0.5, b - 1), q = Math.hypot(u, v); if (q < 1e-9) { out[0] = out[1] = out[2] = 0; return out; }
  const pace = Math.min(2400, 240 + 5200 * Math.sqrt(q)); out[0] = u / q * pace; out[1] = v / q * pace; out[2] = pace; return out;
}
const cellOf = (o, x, y) => { const a = Math.floor((x - o.ox) / o.size), b = Math.floor((y - o.oy) / o.size); return a < 0 || b < 0 || a >= o.nx || b >= o.ny ? -1 : b * o.nx + a; };
/// May qi step from one cell to the next? Links are shut by walls; tall furniture is in the way too.
function may(o, i, j) {
  if (i === j) return true; if (j < 0 || !o.node[j] || o.closed[j]) return false; const { nx } = o, d = j - i, ok = (a, b) => b === a + 1 ? o.right[a] > 0 : b === a - 1 ? o.right[b] > 0 : b === a + nx ? o.up[a] > 0 : b === a - nx ? o.up[b] > 0 : false;
  if (Math.abs(d) === 1 || Math.abs(d) === nx) return ok(i, j); const sx = d === nx + 1 || d === -nx + 1 ? 1 : -1; if (Math.abs(d) !== nx - 1 && Math.abs(d) !== nx + 1) return false; return ok(i, i + sx) && ok(i + sx, j) || ok(i, j - sx) && ok(j - sx, j);
}

// ---------- particles ----------
const TAIL = 13, STEP = 1 / 60, EVERY = 4; // points in a tail, seconds, steps from one point to the next
function seedParticles(o) {
  const area = o.node.reduce((a, q) => a + (q > 0 && o.s[0] !== undefined ? 1 : 0), 0) * (o.size / 1000) ** 2, some = Math.max(90, Math.min(520, Math.round(area * 4.2)));
  o.rnd = 1; o.cells = []; for (let i = 0; i < o.n; i++) if (o.node[i] && !o.closed[i] && o.s[i] > 0) o.cells.push(i);
  o.ways = o.gates.filter(g => g.v > 0.002); o.outs = new Map(); for (const g of o.gates) if (g.v < -0.004) for (const c of g.cells) o.outs.set(c, g);
  o.parts = o.cells.length ? Array.from({ length: some }, () => ({ tail: new Float64Array(TAIL * 2) })) : [];
  for (const p of o.parts) { born(o, p, true); p.age = rnd(o) * p.life; } for (let k = 0; k < 90; k++) move(o, STEP);
}
const rnd = o => { o.rnd = (o.rnd * 48271) % 2147483647; return o.rnd / 2147483647; };
function born(o, p, any) {
  p.age = 0; p.life = 5 + rnd(o) * 7; p.go = 0; p.size = 0.7 + rnd(o) * 0.6; p.n = 0;
  // most come in where qi comes in; the others start anywhere, more where it is strong, so quiet rooms show their slow turn too
  const sum = o.ways.reduce((a, g) => a + g.v, 0);
  if (!any && sum > 0 && rnd(o) < 0.45) { let k = rnd(o) * sum; const g = o.ways.find(q => (k -= q.v) <= 0) ?? o.ways[0], a = (rnd(o) - 0.5) * g.e.width * 0.7; p.x = g.x - g.dx * g.long * 0.8 - g.dy * a; p.y = g.y - g.dy * g.long * 0.8 + g.dx * a; p.go = 1; p.gate = g; p.left = g.long * 0.8 + (g.e.kind === T.STAIR ? 0 : g.e.half + o.size * 0.7); p.life += 3; return; }
  let c = o.cells[0]; for (let k = 0; k < 6; k++) { c = o.cells[Math.floor(rnd(o) * o.cells.length)]; if (rnd(o) < o.s[c] / o.top) break; } p.x = o.ox + (c % o.nx + rnd(o)) * o.size; p.y = o.oy + ((c / o.nx | 0) + rnd(o)) * o.size;
}
const wind = [0, 0, 0];
function move(o, dt) {
  for (const p of o.parts) {
    p.age += dt; if (p.age > p.life) { born(o, p); continue; }
    if (!(p.beat = (p.beat ?? 0) + 1 & EVERY - 1)) { for (let k = Math.min(p.n, TAIL - 1); k > 0; k--) { p.tail[k * 2] = p.tail[k * 2 - 2]; p.tail[k * 2 + 1] = p.tail[k * 2 - 1]; } p.tail[0] = p.x; p.tail[1] = p.y; if (p.n < TAIL) p.n++; }
    if (p.go) { const g = p.gate, d = (g.e.flags & T.EF_RUN ? 1900 : 1100) * dt; p.x += g.dx * d; p.y += g.dy * d; p.left -= d; if (p.left <= 0) { if (p.go === 2) p.life = Math.min(p.life, p.age); p.go = 0; } if (p.go === 2) p.life = Math.min(p.life, p.age + p.left / 1100); continue; }
    windAt(o, p.x, p.y, wind); const mx = windAt(o, p.x + wind[0] * dt / 2, p.y + wind[1] * dt / 2, [0, 0, 0]), i = cellOf(o, p.x, p.y); let x = p.x + mx[0] * dt, y = p.y + mx[1] * dt;
    if (!mx[2]) p.life = Math.min(p.life, p.age + 0.6); // it has settled
    if (i >= 0 && !may(o, i, cellOf(o, x, y))) { if (may(o, i, cellOf(o, x, p.y))) y = p.y; else if (may(o, i, cellOf(o, p.x, y))) x = p.x; else { x = p.x; y = p.y; p.life = Math.min(p.life, p.age + 0.5); } }
    p.x = x; p.y = y; const g = o.outs.get(i); if (g && g.e.kind < T.DRAIN) { p.go = 2; p.gate = g; p.left = g.long + (g.e.kind === T.STAIR ? 0 : g.e.half); p.life = p.age + 5; } else if (g) p.life = Math.min(p.life, p.age + 0.5);
  }
}
function drawParticles(ctx, at, o, mm) {
  const parts = o.parts.slice(0, Math.ceil(o.parts.length * Math.min(1, (mm / 0.055) ** 1.4))); // fewer on a small plan
  ctx.lineCap = 'round'; ctx.lineJoin = 'round';
  for (const [colour, extra, alpha] of [['24,54,72', 1.5, 0.2], ['255,255,255', 0, 0.95]]) for (let k = 0; k < TAIL; k++) {
    // a dying one draws its tail in; k 0 is from the particle itself to the last point it left
    ctx.beginPath(); for (const p of parts) { if (p.n < k + 1 || k > (p.life - p.age) * 14) continue; const [ax, ay] = k ? at(p.tail[k * 2 - 2], p.tail[k * 2 - 1]) : at(p.x, p.y), [bx, by] = at(p.tail[k * 2], p.tail[k * 2 + 1]); if (Math.abs(ax - bx) + Math.abs(ay - by) > 60) continue; ctx.moveTo(ax, ay); ctx.lineTo(bx, by); }
    const u = 1 - k / TAIL; ctx.strokeStyle = `rgba(${colour},${alpha * Math.pow(u, 1.4)})`; ctx.lineWidth = 0.5 + 1.6 * u + extra; ctx.stroke();
  }
}

/// Lines along the stream, about evenly spread, for people who asked for less motion and for pictures.
function streamlines(o) {
  const used = new Uint8Array(o.n * 4), slot = (x, y) => { const a = Math.floor((x - o.ox) / o.size * 2), b = Math.floor((y - o.oy) / o.size * 2); return b * o.nx * 2 + a; }, lines = []; seedParticles(o);
  const seeds = []; for (const g of o.gates) if (g.v > 0.002) for (const a of [0, -0.3, 0.3]) seeds.push([g.x + g.dx * (g.e.kind === T.STAIR ? 0 : g.e.half + o.size * 0.7) - g.dy * a * g.e.width, g.y + g.dy * (g.e.kind === T.STAIR ? 0 : g.e.half + o.size * 0.7) + g.dx * a * g.e.width]);
  const order = o.cells.map((c, i) => [c, (i * 7919) % 1013]).sort((a, b) => a[1] - b[1]); for (const [c] of order) seeds.push([o.ox + (c % o.nx + 0.5) * o.size, o.oy + ((c / o.nx | 0) + 0.5) * o.size]);
  for (const [sx, sy] of seeds) {
    if (used[slot(sx, sy)]) continue; let x = sx, y = sy; const line = [x, y], mine = new Map([[slot(x, y), 0]]);
    // round once is enough
    for (let k = 0; k < 500; k++) { windAt(o, x, y, wind); if (!wind[2]) break; const i = cellOf(o, x, y), nx = x + wind[0] / wind[2] * 60, ny = y + wind[1] / wind[2] * 60; if (!may(o, i, cellOf(o, nx, ny))) break; const s = slot(nx, ny); if (used[s]) break; if (!mine.has(s)) { if (mine.size > 90) break; mine.set(s, k); } else if (k - mine.get(s) > 24) break; x = nx; y = ny; line.push(x, y); }
    if (line.length < 24) continue; for (const s of mine.keys()) for (const d of [0, 1, -1, o.nx * 2, -o.nx * 2]) used[s + d] = 1; lines.push(line);
  }
  return lines;
}
function drawLines(ctx, at, o) {
  o.lines ??= streamlines(o); ctx.lineCap = 'round';
  for (const [colour, wide] of [['rgba(24,54,72,.22)', 3], ['rgba(255,255,255,.92)', 1.4]]) {
    ctx.strokeStyle = ctx.fillStyle = colour; ctx.lineWidth = wide;
    for (const l of o.lines) {
      ctx.beginPath(); for (let k = 0; k < l.length; k += 4) ctx[k ? 'lineTo' : 'moveTo'](...at(l[k], l[k + 1])); ctx.stroke();
      const k = Math.floor(l.length * 0.3) * 2, a = at(l[k - 8], l[k - 7]), b = at(l[k], l[k + 1]), t = Math.atan2(b[1] - a[1], b[0] - a[0]), h = 5 + wide / 2; ctx.beginPath(); ctx.moveTo(b[0] + Math.cos(t) * h, b[1] + Math.sin(t) * h); ctx.lineTo(b[0] + Math.cos(t + 2.4) * h * 0.8, b[1] + Math.sin(t + 2.4) * h * 0.8); ctx.lineTo(b[0] + Math.cos(t - 2.4) * h * 0.8, b[1] + Math.sin(t - 2.4) * h * 0.8); ctx.fill();
    }
  }
}

// ---------- the coloured floor ----------
const MM = 25; // of the house in one point of the picture
/// The walls of a floor as corners of solid pieces, with a gap at every opening, but not at the windows shut() names.
function solid(level, shut) {
  const out = [], holes = list(S.K_OPENING, level);
  for (const w of list(S.K_WALL, level)) {
    const { len, ux, uy } = along(w), h = w.thickness / 2, piece = (a, b) => { if (b > a) out.push([[a, -h], [b, -h], [b, h], [a, h]].map(([s, t]) => [w.x0 + ux * s - uy * t, w.y0 + uy * s + ux * t])); }; let from = -h;
    for (const p of holes.filter(p => p.wall === w.id && !(p.type === S.OP_WINDOW && shut(p.id))).sort((a, b) => a.offset - b.offset)) { piece(from, p.offset); from = p.offset + p.width; } piece(from, len + h);
  } return out;
}
function heat(r, o) {
  const small = document.createElement('canvas'); small.width = o.nx; small.height = o.ny; const sc = small.getContext('2d'), img = sc.createImageData(o.nx, o.ny), have = new Uint8Array(o.n), col = new Float32Array(o.n * 3);
  for (let i = 0; i < o.n; i++) if (o.node[i]) { const c = o.s[i] > 0 ? ramp(o.s[i] / FULL) : [140, 140, 146]; col.set(c, i * 3); have[i] = 1; }
  for (let k = 0; k < 2; k++) { const was = have.slice(); for (let i = o.nx + 1; i < o.n - o.nx - 1; i++) if (!was[i]) for (const j of [i + 1, i - 1, i + o.nx, i - o.nx]) if (was[j]) { col.set(col.subarray(j * 3, j * 3 + 3), i * 3); have[i] = 1; break; } } // a little over the edge, the walls cut it off again
  for (let i = 0; i < o.n; i++) if (have[i]) { const p = ((o.ny - 1 - (i / o.nx | 0)) * o.nx + i % o.nx) * 4; img.data[p] = col[i * 3]; img.data[p + 1] = col[i * 3 + 1]; img.data[p + 2] = col[i * 3 + 2]; img.data[p + 3] = 255; } sc.putImageData(img, 0, 0);
  const c = document.createElement('canvas'), W = o.nx * o.size, H = o.ny * o.size; c.width = Math.round(W / MM); c.height = Math.round(H / MM); const x = c.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(small, 0, 0, c.width, c.height);
  const X = v => (v - o.ox) / MM, Y = v => c.height - (v - o.oy) / MM;
  // a glow along the straight runs
  x.globalCompositeOperation = 'source-atop'; x.lineCap = 'butt'; for (const f of r.findings) if (f.level === o.level && A.IsRun(f.rule)) for (let w = 1300; w > 200; w -= 90) { const a = 0.075; x.strokeStyle = `rgba(240,104,48,${a})`; x.lineWidth = w / MM; x.beginPath(); x.moveTo(X(f.line[0]), Y(f.line[1])); x.lineTo(X(f.line[2]), Y(f.line[3])); x.stroke(); }
  // only on floors, not in holes, and not under walls; doorways keep their colour
  x.globalCompositeOperation = 'destination-in'; x.beginPath(); const quad = q => { x.moveTo(X(q.x0), Y(q.y0)); x.lineTo(X(q.x1), Y(q.y0)); x.lineTo(X(q.x1 + q.skewRight), Y(q.y1)); x.lineTo(X(q.x0 + q.skewLeft), Y(q.y1)); x.closePath(); }, slabs = list(S.K_FLOOR, o.level); slabs.filter(q => q.type === S.FLOOR_SOLID).forEach(quad); x.fill('nonzero');
  x.globalCompositeOperation = 'destination-out'; x.beginPath(); slabs.filter(q => q.type === S.FLOOR_VOID).forEach(quad); x.fill('nonzero');
  for (const p of solid(o.level, () => true)) { x.beginPath(); for (const [a, b] of p) x.lineTo(X(a), Y(b)); x.closePath(); x.fill(); }
  return c;
}

// ---------- marks on the plan ----------
const font = (px, w = 600) => `${w} ${px}px system-ui, "Segoe UI", sans-serif`;
function pill(ctx, x, y, text, colour, { px = 11, fill = 'rgba(255,255,255,.95)', icon } = {}) {
  ctx.font = font(px); const w = ctx.measureText(text).width + (icon ? px + 5 : 0) + px * 1.1, h = px + 7; ctx.shadowColor = 'rgba(10,30,45,.28)'; ctx.shadowBlur = 5; ctx.shadowOffsetY = 1; ctx.fillStyle = fill; ctx.beginPath(); ctx.roundRect(x - w / 2, y - h / 2, w, h, h / 2); ctx.fill(); ctx.shadowColor = 'transparent';
  let left = x - w / 2 + px * 0.55; ctx.textBaseline = 'middle'; ctx.textAlign = 'left'; if (icon) { ctx.fillStyle = colour; ctx.beginPath(); ctx.arc(left + px / 2, y, px / 2 + 1.5, 0, 7); ctx.fill(); ctx.fillStyle = '#fff'; ctx.textAlign = 'center'; ctx.font = font(px - 2, 700); sign(ctx, icon, left + px / 2, y); left += px + 5; ctx.textAlign = 'left'; ctx.font = font(px); } ctx.fillStyle = colour; ctx.fillText(text, left, y + 0.5); return [x - w / 2, y - h / 2, w, h];
}
/// A bent-free arrow through a point: as wide as much goes through.
function arrow(ctx, x, y, dx, dy, long, wide, colour, alpha = 1) {
  const nx = -dy, ny = dx, l = long / 2, h = Math.min(long * 0.42, wide * 0.9 + 5), P = (a, b) => [x + dx * a + nx * b, y + dy * a + ny * b]; ctx.globalAlpha = alpha; ctx.beginPath(); ctx.moveTo(...P(-l, wide * 0.28)); ctx.lineTo(...P(l - h, wide / 2)); ctx.lineTo(...P(l - h, wide / 2 + h * 0.42)); ctx.lineTo(...P(l, 0)); ctx.lineTo(...P(l - h, -wide / 2 - h * 0.42)); ctx.lineTo(...P(l - h, -wide / 2)); ctx.lineTo(...P(-l, -wide * 0.28)); ctx.closePath(); ctx.lineJoin = 'round'; ctx.lineWidth = 2.5; ctx.strokeStyle = 'rgba(255,255,255,.95)'; ctx.stroke(); ctx.fillStyle = colour; ctx.fill(); ctx.globalAlpha = 1;
}
/// Where a thing is on the plan, for its mark.
function placeOf(id, t = store.table) {
  const o = HBStore.Find(t, id); if (o < 0) return null; const k = t[o + S.KIND]; if (k === S.K_WALL) return [(t[o + 3] + t[o + 5]) / 2, (t[o + 4] + t[o + 6]) / 2]; if (k === S.K_STAIR) { const h = t[o + S.S_RUN] / 2; return [t[o + 3] + HBStore.Cos(t[o + S.S_DIR]) * h, t[o + 4] + HBStore.Sin(t[o + S.S_DIR]) * h]; } if (k !== S.K_OPENING) return [t[o + 3], t[o + 4]];
  const w = HBStore.Find(t, t[o + S.O_WALL]), u = (t[o + S.O_OFFSET] + t[o + S.O_WIDTH] / 2) / HBStore.WallLength(t, w); return [t[w + 3] + (t[w + 5] - t[w + 3]) * u, t[w + 4] + (t[w + 6] - t[w + 4]) * u];
}
const still = () => typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;

/// Draws the stream on a sheet of its own and takes the walls out of it, so nothing seems to run through them.
let sheet = null;
function onLayer(ctx, o, at, r, paint) {
  const { width, height } = ctx.canvas; sheet ??= document.createElement('canvas'); if (sheet.width !== width || sheet.height !== height) { sheet.width = width; sheet.height = height; } const c = sheet.getContext('2d'); c.setTransform(1, 0, 0, 1, 0, 0); c.clearRect(0, 0, width, height); c.setTransform(ctx.getTransform());
  paint(c); const used = new Set(o.gates.filter(g => g.v < -0.004).map(g => g.e.id)); o.solid ??= solid(o.level, id => !used.has(id)); c.globalCompositeOperation = 'destination-out'; c.fillStyle = '#000'; c.beginPath(); for (const p of o.solid) { p.forEach((q, i) => c[i ? 'lineTo' : 'moveTo'](...at(...q))); c.closePath(); } c.fill('nonzero'); c.globalCompositeOperation = 'source-over';
  ctx.save(); ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.drawImage(sheet, 0, 0); ctx.restore();
}

function draw(ctx, view, r) {
  const o = r?.fields.get(store.level); if (!o || !o.n) return; const [zx, zy] = view.toScreen(0, 0), [ax, ay] = view.toScreen(1000, 0), [bx, by] = view.toScreen(0, 1000), at = (x, y) => [zx + (ax - zx) * x / 1000 + (bx - zx) * y / 1000, zy + (ay - zy) * x / 1000 + (by - zy) * y / 1000], mm = Math.hypot(ax - zx, ay - zy) / 1000; // points on the screen for a mm
  ctx.save(); if (view.pass !== 'top') { o.heat ??= heat(r, o); const [hx, hy] = at(o.ox, o.oy + o.ny * o.size); ctx.imageSmoothingEnabled = true; ctx.globalAlpha = 0.66; ctx.drawImage(o.heat, hx, hy, o.nx * o.size * mm, o.ny * o.size * mm); ctx.globalAlpha = 1;
  if (r.room && r.room.level === store.level) outline(ctx, at, o, r.room.n);
  if (r.q[T.Q_TOTAL] > 0) onLayer(ctx, o, at, r, c => { if (still() || view.time === undefined) drawLines(c, at, o); else { if (!o.parts) seedParticles(o); let dt = Math.max(0, Math.min(0.1, (view.time - (o.time ?? view.time)) / 1000)); o.time = view.time; o.rest = (o.rest ?? 0) + dt; while (o.rest >= STEP) { move(o, STEP); o.rest -= STEP; } drawParticles(c, at, o, mm); } });
  } if (view.pass === 'floor') return void ctx.restore();
  // how much goes through every opening, on this floor, and which way
  const labels = [], arrows = [...view.taken ?? []], wide = v => Math.max(2.5, Math.min(20, Math.sqrt(v) * 26) * Math.min(1.4, Math.max(0.6, mm * 18)));
  for (const g of o.gates) {
    const v = Math.abs(g.v); if (v < 0.004 || g.e.kind >= T.DRAIN) continue; const out = g.v < 0, stair = g.e.kind === T.STAIR, colour = stair ? '#6b4fa0' : out ? OUT : IN, long = Math.max(20, Math.min(64, (stair ? 900 : 2 * g.e.half + 760) * mm)), [x, y] = at(g.x, g.y);
    const w = wide(v); arrow(ctx, x, y, g.dx, -g.dy, long, w, colour); arrows.push([x - long / 2 - 6, y - long / 2 - 6, long + 12, long + 12]); if (v >= 0.015) labels.push([x + g.dx * (long / 2 + 18), y - g.dy * (long / 2 + 13), pc(v), colour]);
  }
  for (const e of r.edges) {
    if (e.kind !== T.INNER || e.level !== store.level || Math.abs(e.flow) < 0.002) continue; const s = e.flow > 0 ? 1 : -1, v = Math.abs(e.flow), dx = e.nx * s, dy = -e.ny * s, long = Math.max(20, Math.min(54, (2 * e.half + 640) * mm)), [x, y] = at(e.x, e.y), run = e.flags & T.EF_RUN;
    // the breath back through the same door, for rooms with one way in
    const to = r.nodes[(s > 0 ? e.b : e.a) - 1]; if (!(e.flags & T.EF_LOOP) && (to.role === T.GATHERING || to.role === T.STAGNANT) && long > 30) { const back = T.OneWay(r.g, r.q, e.e, to.n), k = Math.min(0.42 * e.width * mm, 15); arrow(ctx, x - dy * k, y + dx * k, -dx, -dy, long * 0.62, Math.max(2, wide(back) * 0.42), INSIDE, 0.5); }
    arrows.push([x - long / 2 - 20, y - long / 2 - 20, long + 40, long + 40]); arrow(ctx, x, y, dx, dy, long, wide(v), run ? '#e06a1c' : INSIDE); if (v >= 0.01) labels.push([x + dx * (long / 2 + 17), y + dy * (long / 2 + 12), pc(v), run ? '#c2500c' : INSIDE]);
  }
  for (const q of r.edges) if (q.kind >= T.DRAIN && q.level === store.level && q.flow >= 0.004) { const [x, y] = at(q.x, q.y); ctx.strokeStyle = 'rgba(255,255,255,.95)'; for (const [c, w] of [['rgba(255,255,255,.95)', 4], [OUT, 1.8]]) { ctx.strokeStyle = c; ctx.lineWidth = w; ctx.beginPath(); for (let a = 0; a < 14; a += 0.4) { const d = 1.2 + a * 0.5; ctx.lineTo(x + Math.cos(a) * d, y + Math.sin(a) * d); } ctx.stroke(); } }
  // the finding picked in the panel, with its line
  if (r.pick && r.pick.level === store.level) { const f = r.pick, a = at(f.line[0], f.line[1]), b = at(f.line[2], f.line[3]); ctx.lineCap = 'round'; for (const [c, w] of [['#fff', 6], [SEV[f.sev], 3]]) { ctx.strokeStyle = c; ctx.lineWidth = w; ctx.setLineDash(w === 3 ? [8, 6] : []); ctx.beginPath(); ctx.moveTo(...a); ctx.lineTo(...b); ctx.stroke(); } ctx.setLineDash([]); for (const id of [f.id, f.other]) { const p = id && placeOf(id); if (p) { const [x, y] = at(...p); ctx.strokeStyle = SEV[f.sev]; ctx.lineWidth = 3; ctx.beginPath(); ctx.arc(x, y, 17, 0, 7); ctx.stroke(); gem(ctx, x, y, 8, SEV[f.sev]); } } }
  // what part each room plays
  // a little under the middle, where a name may stand, or as near to that as the arrows leave room
  const clear = (x, y, big, n, half) => { const from = y + (big ? 24 : 0); for (const d of [0, 26, -52, 52, -78, 78, -104, 104, -130, 130]) { const yy = from + d; if (arrows.some(b => x + half > b[0] && x - half < b[0] + b[2] && yy + 11 > b[1] && yy - 11 < b[1] + b[3])) continue; const [wx, wy] = view.toWorld ? view.toWorld(x, yy) : [(x - zx) / mm, (zy - yy) / mm]; if (o.node[cellOf(o, wx, wy)] === n.n) return yy; } return from; };
  const boxes = []; for (const n of r.nodes) { if (n.level !== store.level || n.area < 1) continue; const [x, y] = at(...middle(r, o, n)), [c, icon] = ROLES[n.role], room = Math.sqrt(n.area) * 1000 * mm; if (room < 46) continue; const yy = clear(x, y, room > 120, n, room > 120 ? 58 : 20); const text = room > 120 ? T.RoleName(n.role) + (n.role === T.CUT_OFF ? '' : ' ' + pc(n.role === T.LEAKING ? n.leaks : n.stays)) : n.role === T.CUT_OFF ? '' : pc(n.stays); boxes.push(text ? pill(ctx, x, yy, text, c, { px: room > 120 ? 12 : 11, icon }) : (dot(ctx, x, yy, c, icon), [x - 9, yy - 9, 18, 18])); }
  for (const [x, y, text, c] of labels) { let yy = y; const hit = b => x + 16 > b[0] && x - 16 < b[0] + b[2] && yy + 8 > b[1] && yy - 8 < b[1] + b[3]; for (let k = 0; k < 3 && boxes.some(hit); k++) yy += 18; boxes.push(pill(ctx, x, yy, text, c, { px: 11 })); }
  // what else the rules mind
  const done = new Set(); for (const f of r.findings) { if (f.level !== store.level || f === r.pick) continue; const p = placeOf(f.id) ?? f.line, key = p[0] + ',' + p[1]; if (done.has(key)) continue; done.add(key); const [x, y] = at(p[0], p[1]); gem(ctx, x, y, 5.5, SEV[f.sev]); }
  ctx.restore();
}
const sign = (ctx, icon, x, y) => { if (icon !== 'dot') { ctx.fillText(icon, x, y + 0.5); return; } ctx.beginPath(); ctx.arc(x, y, 2.4, 0, 7); ctx.fill(); };
const gem = (ctx, x, y, s, c) => { ctx.beginPath(); ctx.moveTo(x, y - s); ctx.lineTo(x + s, y); ctx.lineTo(x, y + s); ctx.lineTo(x - s, y); ctx.closePath(); ctx.fillStyle = c; ctx.strokeStyle = '#fff'; ctx.lineWidth = 3; ctx.lineJoin = 'round'; ctx.stroke(); ctx.fill(); };
const dot = (ctx, x, y, c, icon) => { ctx.fillStyle = c; ctx.beginPath(); ctx.arc(x, y, 9, 0, 7); ctx.fill(); ctx.fillStyle = '#fff'; ctx.font = font(10, 700); ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; sign(ctx, icon, x, y); };
/// The middle of the open floor of a room, as HBFlow found it.
function middle(r, o, n) { const f = r.on.get(n.level).f, c = f[n.room * F.FR_ROW + F.FR_CENTRE] - 1; return c < 0 ? [n.x, n.y] : [o.ox + (c % o.nx + 0.5) * o.size, o.oy + ((c / o.nx | 0) + 0.5) * o.size]; }
function outline(ctx, at, o, n) { ctx.beginPath(); for (let i = 0; i < o.n; i++) if (o.node[i] === n) { const x = o.ox + i % o.nx * o.size, y = o.oy + (i / o.nx | 0) * o.size, s = o.size; for (const [j, a, b, c, d] of [[i + 1, x + s, y, x + s, y + s], [i - 1, x, y, x, y + s], [i + o.nx, x, y + s, x + s, y + s], [i - o.nx, x, y, x + s, y]]) if (o.node[j] !== n) { ctx.moveTo(...at(a, b)); ctx.lineTo(...at(c, d)); } } ctx.lineCap = 'round'; ctx.strokeStyle = '#fff'; ctx.lineWidth = 7; ctx.stroke(); ctx.strokeStyle = INSIDE; ctx.lineWidth = 3; ctx.stroke(); }

// ---------- the panel ----------
const STYLE = `.qi{font:13px/1.45 system-ui,"Segoe UI",sans-serif;display:grid;grid-template-columns:minmax(0,1fr);gap:14px}.qi h4{margin:0 0 6px;font-size:12px;font-weight:650;opacity:.72}.qi p{margin:0}
.qi-top{display:flex;gap:10px;align-items:center}.qi-ring{width:66px;height:66px;flex:none}.qi-ring text{font:700 25px system-ui,"Segoe UI",sans-serif;fill:currentColor}.qi-ring .t{font-size:9px;font-weight:500;opacity:.7}
.qi-bars{display:grid;gap:4px;flex:1;min-width:0}.qi-bar{display:grid;grid-template-columns:minmax(0,1fr) 20px 34px;gap:5px;white-space:nowrap;align-items:center;font-size:12px}.qi-bar i,.qi-s i{display:block;height:6px;border-radius:3px;background:color-mix(in srgb,currentColor 14%,transparent);overflow:hidden}.qi-bar i b,.qi-s i b{display:block;height:100%;border-radius:3px;background:#127a78}.qi-bar span:last-child{text-align:right;font-variant-numeric:tabular-nums;opacity:.8}
.qi-split{display:flex;height:12px;border-radius:6px;overflow:hidden;gap:2px}.qi-split b{min-width:2px}.qi-key{display:flex;flex-wrap:wrap;gap:3px 12px;margin-top:6px;font-size:12px}.qi-key span{display:inline-flex;gap:5px;align-items:center}.qi-key i{width:9px;height:9px;border-radius:3px;flex:none}
.qi ul{list-style:none;margin:0;padding:0;display:grid;gap:4px}.qi li button,.qi tbody tr{cursor:pointer}.qi li button{all:unset;box-sizing:border-box;width:100%;cursor:pointer;display:grid;grid-template-columns:14px 1fr auto;gap:2px 8px;padding:7px 9px;border-radius:8px;background:color-mix(in srgb,currentColor 5%,transparent)}.qi li button:hover,.qi li button[aria-expanded=true],.qi tbody tr:hover,.qi tbody tr.on{background:color-mix(in srgb,currentColor 11%,transparent)}.qi button:focus-visible,.qi tr:focus-visible{outline:2px solid #127a78;outline-offset:1px}
.qi li i{width:9px;height:9px;margin-top:5px;transform:rotate(45deg);border-radius:2px}.qi li small{grid-column:2/-1;opacity:.82;font-size:12px}.qi li em{font-style:normal;font-size:11.5px;opacity:.7}.qi li .why{display:none}.qi li [aria-expanded=true] .why{display:block}
.qi table{width:100%;border-collapse:collapse;font-size:12px}.qi th{text-align:left;font-weight:600;opacity:.7;padding:2px 4px}.qi td{padding:4px;border-top:1px solid color-mix(in srgb,currentColor 12%,transparent)}.qi td:nth-child(3),.qi th:nth-child(3){text-align:right;font-variant-numeric:tabular-nums}.qi td b.r{font-weight:600;white-space:nowrap}.qi-s{width:30px}
.qi-heat{height:9px;border-radius:5px}.qi-ends{display:flex;justify-content:space-between;font-size:11.5px;opacity:.75;margin-top:2px}.qi-note{font-size:12px;opacity:.85;padding-top:10px;border-top:1px solid color-mix(in srgb,currentColor 14%,transparent);display:grid;gap:6px}`;
const el = (tag, attrs = {}, ...kids) => { const e = document.createElement(tag); for (const [k, v] of Object.entries(attrs)) k.startsWith('on') ? e.addEventListener(k.slice(2), v) : k === 'style' ? e.style.cssText = v : e.setAttribute(k, v); e.append(...kids.filter(k => k !== null && k !== undefined)); return e; };
const redraw = () => emit('view');

function panel(root, r) {
  if (!document.getElementById('qi-style')) document.head.append(el('style', { id: 'qi-style' }, STYLE)); root.replaceChildren(); const box = el('div', { class: 'qi' }); root.append(box);
  if (!r || !r.levels.length || !r.nodes.length) { box.append(el('p', {}, 'Nothing to judge yet. Draw a room with walls all round.')); return; }
  const q = r.q, open = q[T.Q_TOTAL] > 0; if (!open) box.append(el('p', {}, 'Qi cannot get in: no room has a front door to the outside. Put one in an outside wall.'));
  else {
    const colour = r.score >= 75 ? '#2f8f58' : r.score >= 50 ? '#c98a0a' : '#d2481f', ring = document.createElementNS('http://www.w3.org/2000/svg', 'svg'); ring.setAttribute('viewBox', '0 0 80 80'); ring.setAttribute('class', 'qi-ring'); ring.setAttribute('role', 'img'); ring.setAttribute('aria-label', `${r.score} of 100`);
    ring.innerHTML = `<circle cx="40" cy="40" r="34" fill="none" stroke="currentColor" stroke-opacity=".13" stroke-width="7"/><circle cx="40" cy="40" r="34" fill="none" stroke="${colour}" stroke-width="7" stroke-linecap="round" stroke-dasharray="${r.score * 2.136} 999" transform="rotate(-90 40 40)"/><text x="40" y="45" text-anchor="middle">${r.score}</text><text class="t" x="40" y="57" text-anchor="middle">of 100</text>`;
    box.append(el('div', { class: 'qi-top' }, ring, el('div', { class: 'qi-bars' }, ...r.parts.map(p => el('div', { class: 'qi-bar' }, el('span', {}, p.name), el('i', {}, el('b', { style: `width:${100 * p.got / p.most}%` })), el('span', {}, `${p.got}/${p.most}`))))));
    const parts = [['Stays in the rooms', q[T.Q_KEPT], '#127a78'], ['Runs straight out', q[T.Q_RUN], '#d2481f'], ['Other doors', q[T.Q_DOORS], '#e39a3b'], ['Windows', q[T.Q_WINDOWS], '#6aa9d8'], ['Drains and chimneys', q[T.Q_DRAINS], '#7a5aa6']].filter(p => p[1] > 0.0005);
    box.append(el('div', {}, el('h4', {}, 'Where the qi that comes in goes'), el('div', { class: 'qi-split' }, ...parts.map(([n, v, c]) => el('b', { style: `flex:${v};background:${c}`, title: `${n}: ${pc(v)}` }))), el('div', { class: 'qi-key' }, ...parts.map(([n, v, c]) => el('span', {}, el('i', { style: `background:${c}` }), `${n} ${pc(v)}`)))));
  }
  // findings
  const names = new Map(levelList().map((l, i) => [l.id, `Floor ${i + 1}`])), many = r.levels.length > 1, ul = el('ul');
  for (const f of r.findings) {
    const b = el('button', { type: 'button', 'aria-expanded': 'false', onclick: () => { const was = r.pick === f; for (const o of ul.querySelectorAll('button')) o.setAttribute('aria-expanded', 'false'); r.pick = was ? null : f; r.room = null; if (!was) { b.setAttribute('aria-expanded', 'true'); goLevel(f.level); } select(was ? [] : [f.id, f.other].filter(i => i > 0 && HBStore.Find(store.table, i) >= 0)); redraw(); } },
      el('i', { style: `background:${SEV[f.sev]}` }), el('span', {}, A.Name(f.rule)), el('em', {}, `${A.Severity(f.sev)}${many ? ', ' + names.get(f.level).toLowerCase() : ''}`), el('small', {}, A.Fix(f.rule)), el('small', { class: 'why' }, A.Says(f.rule)), el('small', { class: 'why' }, 'Who says so: ' + A.Who(f.rule))); ul.append(el('li', {}, b));
  }
  box.append(el('div', {}, el('h4', {}, r.findings.length ? `${r.findings.length} thing${r.findings.length > 1 ? 's' : ''} the rules mind` : 'The rules'), r.findings.length ? ul : el('p', {}, 'Nothing against the rules.')));
  // rooms
  if (open) {
    const body = el('tbody'); for (const n of [...r.nodes].filter(n => n.area >= 1).sort((a, b) => r.levels.indexOf(a.level) - r.levels.indexOf(b.level) || b.strength - a.strength)) {
      const go = () => { const was = r.room === n; for (const t of body.children) t.classList.remove('on'); r.room = was ? null : n; r.pick = null; if (!was) { row.classList.add('on'); goLevel(n.level); } redraw(); };
      const row = el('tr', { tabindex: '0', title: T.RoleMeans(n.role), onclick: go, onkeydown: e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); go(); } } }, el('td', {}, n.name, many ? el('small', { style: 'opacity:.65' }, ' ' + names.get(n.level).toLowerCase()) : null), el('td', {}, el('b', { class: 'r', style: `color:color-mix(in srgb,${ROLES[n.role][0]} 78%,currentColor)` }, T.RoleName(n.role))), el('td', {}, n.role === T.CUT_OFF ? '' : pc(n.stays)), el('td', { class: 'qi-s', title: `Strength ${n.strength.toFixed(2)}` }, el('i', {}, el('b', { style: `width:${Math.min(100, 100 * n.strength / FULL)}%;background:${css(ramp(n.strength / FULL))}` })))); body.append(row);
    }
    box.append(el('div', {}, el('h4', {}, 'Rooms'), el('table', {}, el('thead', {}, el('tr', {}, el('th', {}, 'Room'), el('th', {}, 'Part it plays'), el('th', {}, 'Settles'), el('th', {}, 'Strength'))), body)));
    box.append(el('div', {}, el('h4', {}, 'Colours'), el('div', { class: 'qi-heat', style: `background:linear-gradient(90deg,${RAMP.map(c => css(c.slice(1))).join()})` }), el('div', { class: 'qi-ends' }, el('span', {}, 'little qi, stale'), el('span', {}, 'strong, near the front door'))));
  }
  box.append(el('div', { class: 'qi-note' }, el('p', {}, el('b', {}, 'Tradition: '), 'the rules, and the idea that qi comes in at the front door, should go round the rooms, and is lost through a back door straight ahead or down the drains. Schools disagree, and there is no evidence that it works.'), el('p', {}, el('b', {}, 'Ours: '), 'the map, the arrows, every percentage and the score. No school publishes such numbers. It says nothing about air or heat: see Drafts for that.')));
  if (r.g[T.G_FULL] === 1 || [...r.on.values()].some(f => A.TooBig(f.job))) box.append(el('p', {}, 'This house is too big to judge all of it. Some rooms or openings were left out.'));
}

// ---------- 3D ----------
function draw3d(THREE, group, r) {
  for (const [level, o] of r.fields) {
    if (!o.n) continue; o.heat ??= heat(r, o); const z = HBGeom.Elevation(store.table, level) / 1000, tex = new THREE.CanvasTexture(o.heat); if (THREE.SRGBColorSpace) tex.colorSpace = THREE.SRGBColorSpace; const W = o.nx * o.size / 1000, H = o.ny * o.size / 1000;
    const sheet = new THREE.Mesh(new THREE.PlaneGeometry(W, H), new THREE.MeshBasicMaterial({ map: tex, transparent: true, opacity: 0.75, depthWrite: false })); sheet.rotation.x = -Math.PI / 2; sheet.position.set(o.ox / 1000 + W / 2, z + 0.02, -(o.oy / 1000 + H / 2)); group.add(sheet); if (!(r.q[T.Q_TOTAL] > 0)) continue;
    o.lines ??= streamlines(o); const pts = []; for (const l of o.lines) for (let k = 0; k + 7 < l.length; k += 6) { const e = Math.min(k + 6, l.length - 2); pts.push(l[k] / 1000, z + 0.06, -l[k + 1] / 1000, l[e] / 1000, z + 0.06, -l[e + 1] / 1000); }
    const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(pts, 3)); group.add(new THREE.LineSegments(geo, new THREE.LineBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.9 })));
  }
}

async function run(tick = () => true) {
  const r = await runHouse(store.table, tick); if (!r) return null; nameRooms(r); r.fields = new Map(); r.pick = null; r.room = null;
  for (const l of r.levels) { r.fields.set(l, makeField(r, l)); if (await tick() === false) return null; } return r;
}

/// For the tests.
export const inside = { makeField, seedParticles, move, cellOf };

/// animate: draw wants to be called every frame, with view.time in ms.
export default { id: 'flow', title: 'Feng shui', about: 'Where qi comes in, how it goes through the rooms, and where it leaves. Tradition, drawn our way.', animate: true, run, draw, panel, draw3d };
