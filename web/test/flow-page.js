// A bare plan with the feng shui overlay and its panel beside it, for web/test/flow.mjs. The editor's own plan is another matter.
import overlay, { inside } from '../editor/analysis/flow.js';
import { runHouse } from '../editor/analysis/topo.js';
import * as THREE from 'three';
import * as K from '../kernel.js';
import { store, open, on, list, goLevel } from '../editor/store.js';
const { HBSchema: S } = K, canvas = document.querySelector('canvas'), ctx = canvas.getContext('2d'); let result = null, view;
function plan() {
  const w = canvas.clientWidth, h = canvas.clientHeight, d = devicePixelRatio; if (canvas.width !== w * d) { canvas.width = w * d; canvas.height = h * d; } ctx.setTransform(d, 0, 0, d, 0, 0); const dark = matchMedia('(prefers-color-scheme: dark)').matches; ctx.fillStyle = dark ? '#1a2126' : '#f7f8f8'; ctx.fillRect(0, 0, w, h);
  const fl = list(S.K_FLOOR), x0 = Math.min(...fl.map(f => f.x0)) - 1500, x1 = Math.max(...fl.map(f => f.x1)) + 1500, y0 = Math.min(...fl.map(f => f.y0)) - 1500, y1 = Math.max(...fl.map(f => f.y1)) + 1500, k = Math.min(w / (x1 - x0), h / (y1 - y0)), X = w / 2 - (x0 + x1) / 2 * k, Y = h / 2 + (y0 + y1) / 2 * k;
  view = { toScreen: (x, y) => [X + x * k, Y - y * k], scale: k, time: performance.now() }; const at = view.toScreen, poly = (pts, fill, line) => { ctx.beginPath(); pts.forEach(p => ctx.lineTo(...at(...p))); ctx.closePath(); if (fill) { ctx.fillStyle = fill; ctx.fill(); } if (line) { ctx.strokeStyle = line; ctx.lineWidth = 1; ctx.stroke(); } };
  for (const f of fl) poly([[f.x0, f.y0], [f.x1, f.y0], [f.x1 + f.skewRight, f.y1], [f.x0 + f.skewLeft, f.y1]], f.type ? (dark ? '#1a2126' : '#e8e8e8') : (dark ? '#283238' : '#fff'));
  const turned = (x, y, a, f0, f1, hw) => { const c = K.HBStore.Cos(a), s = K.HBStore.Sin(a); return [[f0, -hw], [f1, -hw], [f1, hw], [f0, hw]].map(([p, q]) => [x + c * p - s * q, y + s * p + c * q]); };
  for (const u of list(S.K_FURNITURE)) poly(turned(u.x, u.y, u.facing, -u.depth / 2, u.depth / 2, u.width / 2), dark ? '#39464e' : '#f1efec', dark ? '#75848c' : '#a09a92'); for (const u of list(S.K_STAIR)) for (let i = 0; i < u.steps; i++) poly(turned(u.x, u.y, u.direction, u.run * i / u.steps, u.run * (i + 1) / u.steps, u.width / 2), null, '#99908a');
  for (const q of list(S.K_WALL)) { const l = Math.hypot(q.x1 - q.x0, q.y1 - q.y0), a = [q.x0, q.y0], ux = (q.x1 - q.x0) / l, uy = (q.y1 - q.y0) / l, t = q.thickness / 2, bar = (s, e, h, c) => poly([[s, -h], [e, -h], [e, h], [s, h]].map(([p, r]) => [a[0] + ux * p - uy * r, a[1] + uy * p + ux * r]), c); let from = -t; for (const o of list(S.K_OPENING).filter(o => o.wall === q.id).sort((m, n) => m.offset - n.offset)) { bar(from, o.offset, t, dark ? '#cfd8dc' : '#2b3338'); from = o.offset + o.width; if (o.type === S.OP_WINDOW) bar(o.offset, from, t * 0.5, '#7fb6d9'); } bar(from, l + t, t, dark ? '#cfd8dc' : '#2b3338'); }
  if (result) overlay.draw(ctx, view, result);
}
const frame = () => { if (store.table) plan(); requestAnimationFrame(frame); };
window.test = { store, three() { const g = new THREE.Group(); overlay.draw3d(THREE, g, result); return g.children.map(c => { c.geometry.computeBoundingBox(); const b = c.geometry.boundingBox.clone().applyMatrix4((c.updateMatrixWorld(), c.matrixWorld)); return [c.type, b.min.x, b.max.x, b.min.y, b.min.z, b.max.z]; }); }, goLevel, inside, runHouse, K, overlay, get result() { return result; }, get view() { return view; }, plan, async house(json) { open(json); result = null; result = await overlay.run(); overlay.panel(document.querySelector('aside'), result); } }; on('view', () => {}); requestAnimationFrame(frame);
