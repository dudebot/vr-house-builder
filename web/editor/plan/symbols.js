// How things look from above. A symbol is a list of simple shapes in mm: x to the thing's own left, y to its front, 0,0 its middle.
//   ['r', x, y, w, h, radius, tone]   box from its corner       ['c', x, y, r, tone]          circle
//   ['e', x, y, rx, ry, tone]         ellipse                   ['p', tone, x, y, x, y, ...]  closed shape
//   ['l', x, y, x, y, ...]            line                      ['a', x, y, r, from, to]      arc, degrees, clockwise on paper
// tone: 0 only an outline, 1 the body, 2 a darker part, 3 a thin detail without fill.
// Core will have its own (HBSymbol). symbol() is the one place that chooses, so nothing else changes when it comes.
import * as K from '../../kernel.js';
const { HBSchema: S } = K;

/// Set by whoever knows Core's shapes: (kind, type, style, w, d, extra) => shapes as above, or null to use the ones here.
export const source = { read: null };
export function symbol(type, style, w, d) { return source.read?.(S.K_FURNITURE, type, style, w, d, 0) ?? draw(type, w, d); }

const range = n => Array.from({ length: n }, (_, i) => i);
function draw(type, w, d) {
  const x = -w / 2, y = -d / 2, m = Math.min(w, d), all = (r = 0, tone = 1) => ['r', x, y, w, d, r, tone], back = (h, tone = 2, r = 0) => ['r', x, y, w, h, r, tone];
  // a piece in from the edges: left, back, right, front
  const at = (l, b, r, f, rad = 0, tone = 0) => ['r', x + l, y + b, w - l - r, d - b - f, rad, tone];
  switch (type) {
    case S.FU_BED: { const n = w > 1250 ? 2 : 1, pw = (w - 100 - 60 * (n - 1)) / n; return [all(30), back(60), ...range(n).map(i => ['r', x + 50 + i * (pw + 60), y + 110, pw, 360, 90, 1]), ['r', x, y + 620, w, d - 620, 30, 2], ['p', 1, x, y + 620, x + w, y + 620, x + w, y + 860, x, y + 860]]; }
    case S.FU_BUNK_BED: return [all(30), at(50, 60, 50, 30, 20, 0), ['r', x + 110, y + 100, w - 220, 320, 80, 1], ['l', x + 50, y + 560, x + w - 50, y + 560], ...range(5).map(i => ['l', x + w, y + d - 700 + i * 130, x + w - 110, y + d - 700 + i * 130])];
    case S.FU_CRIB: return [all(30), at(50, 50, 50, 50, 20, 1), ['r', x + 130, y + 100, w - 260, 220, 70, 0], ...range(9).map(i => ['l', x, y + d * (i + 1) / 10, x + 50, y + d * (i + 1) / 10]), ...range(9).map(i => ['l', -x, y + d * (i + 1) / 10, -x - 50, y + d * (i + 1) / 10])];
    case S.FU_SOFA: { const a = Math.min(200, w * 0.12), n = w > 1700 ? 3 : 2, c = (w - 2 * a) / n; return [all(90, 2), ...range(n).map(i => ['r', x + a + i * c, y + d * 0.26, c, d * 0.72, 50, 1]), ['r', x, y, a, d, 70, 2], ['r', -x - a, y, a, d, 70, 2]]; }
    case S.FU_SECTIONAL: { const k = Math.min(950, d * 0.55), b = 220; return [['p', 2, x, y, -x, y, -x, -y, -x - k, -y, -x - k, y + k, x, y + k], ['r', x + 160, y + b, (w - k - 160) / 2, k - b - 20, 50, 1], ['r', x + 160 + (w - k - 160) / 2, y + b, (w - k - 160) / 2, k - b - 20, 50, 1], ['r', -x - k + 20, y + b, k - b - 20, k - b, 50, 1], ['r', -x - k + 20, y + k, k - b - 20, d - k - 20, 50, 1]]; }
    case S.FU_ARMCHAIR: return [all(110, 2), at(w * 0.19, d * 0.25, w * 0.19, 10, 60, 1), ['r', x, y + 40, w * 0.19, d - 60, 60, 2], ['r', -x - w * 0.19, y + 40, w * 0.19, d - 60, 60, 2]];
    case S.FU_CHAIR: return [['r', x + 20, y + 40, w - 40, d - 40, 60, 1], ['r', x, y, w, 60, 25, 2]];
    case S.FU_OFFICE_CHAIR: return [...range(5).map(i => { const a = (i * 72 + 90) * Math.PI / 180; return ['l', 0, 0, m * 0.48 * Math.cos(a), m * 0.48 * Math.sin(a)]; }), ['c', 0, 0, m * 0.38, 1], ['r', x + w * 0.16, y + 20, w * 0.68, 80, 40, 2]];
    case S.FU_STOOL: return [['c', 0, 0, m / 2, 1], ['c', 0, 0, m / 2 - 45, 3]];
    case S.FU_OTTOMAN: return [all(60), at(50, 50, 50, 50, 40, 3)];
    case S.FU_BENCH: return [all(20), ['l', x, y + d / 3, -x, y + d / 3], ['l', x, y + d * 2 / 3, -x, y + d * 2 / 3]];
    case S.FU_TABLE: return [all(25), at(40, 40, 40, 40, 10, 3)];
    case S.FU_COFFEE_TABLE: return [all(60), at(45, 45, 45, 45, 40, 3)];
    case S.FU_DESK: return [all(10), ['r', x + w * 0.3, y + 70, w * 0.4, 60, 10, 2], ['r', x + w * 0.33, y + d * 0.52, w * 0.34, d * 0.22, 10, 3], ['r', -x - w * 0.2, y + d * 0.52, w * 0.08, d * 0.2, 25, 3]];
    case S.FU_STOVE: { const r = m * 0.14; return [all(8), back(55), ...[[-1, -0.55], [1, -0.55], [-1, 0.75], [1, 0.75]].flatMap(([a, b], i) => [['c', a * w * 0.24, 25 + b * d * 0.24, r * (i % 3 ? 1 : 1.2), 0], ['c', a * w * 0.24, 25 + b * d * 0.24, r * 0.45, 3]]), ['l', x, -y - 35, -x, -y - 35]]; }
    case S.FU_CABINET: case S.FU_ISLAND: { const n = Math.max(1, Math.round(w / 600)); return [all(), at(0, 0, 0, 30, 0, 3), ...range(n - 1).map(i => ['l', x + w * (i + 1) / n, -y - 30, x + w * (i + 1) / n, -y])]; }
    case S.FU_UPPER_CABINET: return [all(0, 0), ['l', x, y, -x, -y], ['l', x, -y, -x, y]];
    case S.FU_MICROWAVE: return [all(10), at(30, 30, w * 0.28, 60, 10, 3)];
    case S.FU_RANGE_HOOD: return [all(0, 0), at(w * 0.33, 0, w * 0.33, d * 0.45, 0, 0)];
    case S.FU_FRIDGE: return [all(15), at(0, 0, 0, 70, 10, 3), ['l', x, y, -x, -y - 70], ['l', -x, y, x, -y - 70], ['l', 0, -y - 70, 0, -y]];
    case S.FU_SINK: return [all(12), at(w * 0.12, d * 0.24, w * 0.12, d * 0.12, 60, 2), ['c', 0, d * 0.06, 28, 0], ['l', 0, y + 50, 0, y + d * 0.36], ['c', 0, y + 50, 28, 1]];
    case S.FU_DISHWASHER: return [all(), ['l', x, -y - 40, -x, -y - 40], ['l', x, y, -x, -y - 40], ['l', -x, y, x, -y - 40]];
    case S.FU_TOILET: return [['r', x + 20, y, w - 40, d * 0.28, 40, 1], ['e', 0, d * 0.14, w * 0.38, d * 0.35, 1], ['e', 0, d * 0.16, w * 0.27, d * 0.25, 2]];
    case S.FU_SHOWER: return [all(), at(40, 40, 40, 40, 20, 2), ['l', x + 40, y + 40, -x - 40, -y - 40], ['l', -x - 40, y + 40, x + 40, -y - 40], ['c', 0, 0, 45, 1]];
    case S.FU_BATH: return [all(20), w > d ? at(70, 70, 70, 70, d * 0.36, 2) : at(70, 70, 70, 70, w * 0.36, 2), w > d ? ['c', x + 190, 0, 28, 1] : ['c', 0, y + 190, 28, 1]];
    case S.FU_WARDROBE: { const n = Math.max(3, Math.round(w / 110)); return [all(), ['l', x + 30, 0, -x - 30, 0], ...range(n).map(i => ['l', x + w * (i + 0.5) / n - 25, y + 70 + i % 2 * 25, x + w * (i + 0.5) / n + 25, -y - 70 - i % 3 * 18]), ['l', x, -y - 25, -x, -y - 25]]; }
    case S.FU_DRESSER: case S.FU_CONSOLE: { const n = Math.max(1, Math.round(w / 700)); return [all(8), ['l', x, -y - 30, -x, -y - 30], ...range(n).map(i => ['c', x + w * (i + 0.5) / n, -y - 15, 14, 0])]; }
    case S.FU_NIGHTSTAND: return [all(12), ['c', 0, 0, m * 0.27, 2], ['c', 0, 0, m * 0.12, 1]];
    case S.FU_BOOKSHELF: { const n = Math.max(2, Math.round(w / 90)); return [all(), at(20, 25, 20, 60, 0, 0), ...range(n - 1).map(i => ['l', x + 20 + (w - 40) * (i + 1) / n, y + 25, x + 20 + (w - 40) * (i + 1) / n + (i % 5 === 3 ? 25 : 0), -y - 60])]; }
    case S.FU_WATER_HEATER: return [['c', 0, 0, m / 2, 1], ['c', 0, 0, m / 2 - 40, 3], ['c', -m * 0.2, -m * 0.1, 26, 2], ['c', m * 0.2, -m * 0.1, 26, 2], ['c', 0, m * 0.16, 45, 0]];
    case S.FU_FURNACE: return [all(), at(60, 60, 60, d * 0.45, 0, 2), ['l', x + 60, y + 60, -x - 60, -y - d * 0.45], ['c', 0, -y - d * 0.2, 60, 0]];
    case S.FU_HEAT_PUMP: return [all(20), ['c', -w * 0.12, 0, m * 0.4, 0], ['c', -w * 0.12, 0, m * 0.08, 2], ...range(4).map(i => ['l', w * 0.32 + i * w * 0.04, y + 40, w * 0.32 + i * w * 0.04, -y - 40])];
    case S.FU_WASHER: return [all(20), back(90), ['c', 0, 40, m * 0.33, 2], ['c', 0, 40, m * 0.22, 0]];
    case S.FU_DRYER: return [all(20), back(90), ['c', 0, 40, m * 0.33, 1], ['l', -m * 0.2, 40, m * 0.2, 40], ['l', 0, 40 - m * 0.2, 0, 40 + m * 0.2]];
    case S.FU_TV: return [all(8), ['p', 2, x + w * 0.06, y + d * 0.35, -x - w * 0.06, y + d * 0.35, -x - w * 0.1, y + d * 0.55, x + w * 0.1, y + d * 0.55]];
    case S.FU_LAMP: return [['c', 0, 0, m / 2, 1], ['c', 0, 0, m * 0.2, 2], ['l', -m / 2, 0, m / 2, 0], ['l', 0, -m / 2, 0, m / 2]];
    case S.FU_PLANT: return [...range(9).map(i => { const a = i * 40 * Math.PI / 180, r = m * (i % 2 ? 0.5 : 0.42), c = Math.cos(a), s = Math.sin(a), k = m * 0.11; return ['p', 1, 0, 0, c * r * 0.55 - s * k, s * r * 0.55 + c * k, c * r, s * r, c * r * 0.55 + s * k, s * r * 0.55 - c * k]; }), ['c', 0, 0, m * 0.1, 2]];
    case S.FU_RUG: return [all(0, 1), at(70, 70, 70, 70, 0, 3), at(110, 110, 110, 110, 0, 3)];
    case S.FU_RADIATOR: { const n = Math.max(3, Math.round(w / 90)); return [all(), ...range(n - 1).map(i => ['l', x + w * (i + 1) / n, y, x + w * (i + 1) / n, -y])]; }
    case S.FU_FIREPLACE: return [all(0, 2), ['p', 1, x + w * 0.22, -y, x + w * 0.32, y + d * 0.25, -x - w * 0.32, y + d * 0.25, -x - w * 0.22, -y]];
    case S.FU_CEILING_FAN: return [...range(4).map(i => { const c = [1, 0, -1, 0][i], s = [0, 1, 0, -1][i], r = m / 2, k = m * 0.05; return ['p', 0, c * r * 0.18 - s * k * 0.6, s * r * 0.18 + c * k * 0.6, c * r - s * k, s * r + c * k, c * r + s * k, s * r - c * k, c * r * 0.18 + s * k * 0.6, s * r * 0.18 - c * k * 0.6]; }), ['c', 0, 0, m * 0.09, 1]];
    case S.FU_MIRROR: return [all(0, 2)];
    case S.FU_PIANO: return [all(8), ['r', x + 60, -y - 190, w - 120, 150, 0, 1], ...range(Math.round(w / 60)).map(i => ['l', x + 60 + i * 60, -y - 190, x + 60 + i * 60, -y - 40])];
    case S.FU_COAT_RACK: return [all(0), ...range(5).map(i => ['l', x + w * (i + 0.5) / 5, y + 20, x + w * (i + 0.5) / 5, y + d * 0.75])];
    case S.FU_CAR: return [all(w * 0.24), ['p', 2, x + w * 0.14, -y - d * 0.3, -x - w * 0.14, -y - d * 0.3, -x - w * 0.2, -y - d * 0.42, x + w * 0.2, -y - d * 0.42], ['p', 2, x + w * 0.16, y + d * 0.2, -x - w * 0.16, y + d * 0.2, -x - w * 0.2, y + d * 0.12, x + w * 0.2, y + d * 0.12], ['r', x + w * 0.14, y + d * 0.2, w * 0.72, d * 0.38, 60, 0], ['r', x - 70, -y - d * 0.36, 90, 130, 30, 1], ['r', -x - 20, -y - d * 0.36, 90, 130, 30, 1]];
    case S.FU_WORKBENCH: return [all(), ['l', x, y + 120, -x, y + 120], ['r', -x - 260, -y - 170, 160, 190, 10, 2]];
    case S.FU_TREADMILL: return [all(30), at(110, d * 0.2, 110, 40, 10, 2), ['r', x + 40, y + 60, w - 80, 160, 30, 1]];
    case S.FU_POOL_TABLE: return [all(50), at(110, 110, 110, 110, 10, 2), ...[-1, 1].flatMap(a => [-1, 0, 1].map(b => ['c', a * (w / 2 - 90), b * (d / 2 - 90), 50, 0]))];
    default: return [all(10), ['l', x, y, -x, -y], ['l', -x, y, x, -y]];
  }
}

/// Pieces that hang above the height a plan is cut at are drawn with dashed lines, as on paper.
export const overhead = type => type === S.FU_UPPER_CABINET || type === S.FU_RANGE_HOOD || type === S.FU_CEILING_FAN;

/// Paints shapes with the pen at the thing's middle, turned. s: pixels per mm; body, dark: fills.
export function paint(c, shapes, s, look) {
  for (const p of shapes) {
    const [kind] = p; let tone = 3; c.beginPath();
    if (kind === 'r') { tone = p[6]; const w = p[3] * s, h = p[4] * s, r = Math.max(0, Math.min(p[5] * s, Math.abs(w) / 2, Math.abs(h) / 2)); r > 0.5 ? c.roundRect(p[1] * s, p[2] * s, w, h, r) : c.rect(p[1] * s, p[2] * s, w, h); }
    else if (kind === 'c') { tone = p[4]; c.arc(p[1] * s, p[2] * s, Math.max(0, p[3] * s), 0, 2 * Math.PI); }
    else if (kind === 'e') { tone = p[5]; c.ellipse(p[1] * s, p[2] * s, p[3] * s, p[4] * s, 0, 0, 2 * Math.PI); }
    else if (kind === 'a') c.arc(p[1] * s, p[2] * s, p[3] * s, p[4] * Math.PI / 180, p[5] * Math.PI / 180);
    else { const n = kind === 'p' ? 2 : 1; if (n === 2) tone = p[1]; for (let i = n; i < p.length; i += 2) i === n ? c.moveTo(p[i] * s, p[i + 1] * s) : c.lineTo(p[i] * s, p[i + 1] * s); if (n === 2) c.closePath(); }
    if (tone === 1 || tone === 2) { c.fillStyle = tone === 1 ? look.body : look.dark; c.fill(); }
    c.strokeStyle = tone === 3 ? look.thin : look.line; c.lineWidth = tone === 3 ? look.width * 0.7 : look.width; c.stroke();
  }
}
