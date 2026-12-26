// Draws the plan symbols of Core (HBSymbol) on any canvas-like context. Works out every point itself, so it also suits the paper sheet.
import * as K from '../../kernel.js';
const { HBSymbol: Q, HBProps, HBSchema: S } = K, RAD = Math.PI / 180, known = new Map(), pose = new Float64Array(5), shape = new Int32Array(HBProps.SHAPE);

/// The primitives of a shape as an Int32Array, or null when Core has none. Equal pieces share one.
export function primitives(kind, type, style, w, d, extra) {
  const key = [kind, type, style, w, d, extra].join(); let q = known.get(key); if (q !== undefined) return q;
  const room = new Int32Array(Q.MAX * Q.STRIDE), n = Q.Draw(kind, type, style, w, d, extra, room); q = n > 0 ? room.slice(0, n * Q.STRIDE) : null;
  if (known.size > 2000) known.clear(); known.set(key, q); return q;
}

/// Draws a record of the house. pen: { width, colours: { line, thin, body, soft, dark, water, glass, wood, green, text }, font }. False when Core has no symbol for it.
export function drawRecord(c, v, t, o, pen) {
  const kind = t[o + S.KIND]; if (!HBProps.Shape(t, o, shape)) return false; HBProps.Pose(t, o, pose);
  const style = kind === S.K_FURNITURE ? t[o + S.U_STYLE] : kind === S.K_OPENING ? t[o + S.O_STYLE] : 0, extra = kind === S.K_OPENING ? shape[HBProps.S_EXTRA] & 3 : 0;
  const q = primitives(kind, shape[HBProps.S_TYPE], style, shape[HBProps.S_W], shape[HBProps.S_D], extra); if (!q) return false;
  const [px, py, , ux, uy] = pose; draw(c, q, (x, y) => v.toScreen(px + x * ux - y * uy, py + x * uy + y * ux), v.scale, pen); return true;
}

const LOOK = [null, 'body', 'soft', 'dark', 'water', 'glass', 'wood', 'green'];
function draw(c, q, at, scale, pen) {
  const k = pen.colours; c.save(); c.lineJoin = 'round'; c.lineCap = 'butt'; let points = [];
  const turn = (x, y, rx, ry, a0, a1) => { const n = Math.max(3, Math.min(48, Math.ceil(Math.max(rx, ry) * scale / 2) + Math.ceil((a1 - a0) / 24))), l = []; for (let i = 0; i <= n; i++) { const a = (a0 + (a1 - a0) * i / n) * RAD; l.push([x + rx * Math.cos(a), y + ry * Math.sin(a)]); } return l; };
  const path = (l, tone, close) => {
    const p = tone & 7, fill = LOOK[tone >> 3]; c.beginPath(); l.forEach(([x, y], i) => i ? c.lineTo(...at(x, y)) : c.moveTo(...at(x, y))); if (close) c.closePath();
    if (fill && close) { c.fillStyle = k[fill]; c.fill(); } if (!p) return;
    c.strokeStyle = p === Q.PEN_THIN ? k.thin : k.line; c.lineWidth = pen.width * (p === Q.PEN_HEAVY ? 1.7 : p === Q.PEN_THIN ? 0.8 : 1); c.setLineDash(p === Q.PEN_DASHED ? [5, 3] : []); c.stroke(); c.setLineDash([]);
  };
  for (let i = 0; i < q.length; i += Q.STRIDE) {
    const [op, x0, y0, x1, y1, r, a0, a1, tone] = q.subarray(i, i + Q.STRIDE);
    if (op === Q.LINE) path([[x0, y0], [x1, y1]], tone, false);
    else if (op === Q.RECT) { const m = Math.min(r, (x1 - x0) / 2, (y1 - y0) / 2); path(m * scale < 1 ? [[x0, y0], [x1, y0], [x1, y1], [x0, y1]] : [...turn(x1 - m, y1 - m, m, m, 0, 90), ...turn(x0 + m, y1 - m, m, m, 90, 180), ...turn(x0 + m, y0 + m, m, m, 180, 270), ...turn(x1 - m, y0 + m, m, m, 270, 360)], tone, true); }
    else if (op === Q.ARC) path(turn(x0, y0, r, r, a0, a1), tone, false);
    else if (op === Q.OVAL) path(turn(x0, y0, x1, y1, 0, 360), tone, true);
    else if (op === Q.POINT) { points.push([x0, y0]); if (r) { path(points, tone, true); points = []; } }
    else if (op === Q.TEXT && r * scale >= 5) { c.font = `600 ${(r * scale).toFixed(1)}px ${pen.font}`; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = k.text; c.fillText(Q.Label(a0), ...at(x0, y0)); }
  }
  c.restore();
}
