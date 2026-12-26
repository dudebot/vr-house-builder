// The 2D floor plan: a canvas that shows the open house and takes the mouse, a pen or fingers. The parts are in plan/:
//   graph.js  walls and their joints        rooms.js    closed rooms of any shape       draw.js   the drawing, for screen and paper
//   dims.js   lengths, dimension strings    symbols.js  furniture from above            svg.js    a pen that writes SVG
//   hit.js    what is under the pointer     snap.js     lining up, distances            moves.js  changes, tried on a copy
//   tools.js  gestures
import * as K from '../kernel.js';
import { store, on, newGroup } from './store.js';
import { records } from '../layout.js';
import { readLook, paint, PAPER, fade, footprint, openingPoly, floorPoly, devicePlace, northArrow, scaleBar, rulers, TIER } from './plan/draw.js';
import { solids, wallOf, graph } from './plan/graph.js';
import { strings, dimLine, fmt } from './plan/dims.js';
import { handles } from './plan/hit.js';
import { createTools } from './plan/tools.js';
import { SvgPen } from './plan/svg.js';
export { rooms, USE_NAMES } from './plan/rooms.js';
export { fmt, fmtArea, parse } from './plan/dims.js';
const { HBSchema: S, HBStore } = K, BAND = 18;

function makeView(width, height, scale = 0.05, cx = 0, cy = 0) {
  return { width, height, scale, cx, cy, toScreen(x, y) { return [(x - this.cx) * this.scale + this.width / 2, this.height / 2 - (y - this.cy) * this.scale]; }, toWorld(px, py) { return [(px - this.width / 2) / this.scale + this.cx, (this.height / 2 - py) / this.scale + this.cy]; } };
}
/// The box round everything on a level (0: all levels), or null.
function extent(t, level) {
  let b = null; const add = p => { for (const { x, y } of p) b = b ? { x0: Math.min(b.x0, x), y0: Math.min(b.y0, y), x1: Math.max(b.x1, x), y1: Math.max(b.y1, y) } : { x0: x, y0: y, x1: x, y1: y }; };
  for (const o of records(t, S.K_WALL, level)) { const h = t[o + S.W_THICK] / 2; for (const c of [S.X0, S.X1]) add([{ x: t[o + c] - h, y: t[o + c + 1] - h }, { x: t[o + c] + h, y: t[o + c + 1] + h }]); } for (const o of records(t, S.K_FLOOR, level)) add(floorPoly(t, o)); for (const k of [S.K_FURNITURE, S.K_STAIR]) for (const o of records(t, k, level)) add(footprint(t, o)); return b;
}

/// options.overlay() gives the analysis to draw over the floors, { draw(ctx, view, result), result, animate }, or null.
/// options.insets { left, top, right, bottom }: pixels of the canvas that lie under panels of the page.
export function createPlan(canvas, options = {}) {
  const c = canvas.getContext('2d'), v = makeView(0, 0), calm = matchMedia('(prefers-reduced-motion: reduce)');
  const p = { v, canvas, look: null, labels: [], handles: [], mouse: { x: 0, y: 0, inside: false, down: false, e: null }, touch: false, show: null, lines: [], gaps: [], dims: [], tag: null, band: null, tape: null, cursor: 'default', draw };
  const tools = createTools(p), view = { time: 0, get scale() { return v.scale; }, get width() { return v.width; }, get height() { return v.height; }, toScreen: (x, y) => v.toScreen(x, y), toWorld: (x, y) => v.toWorld(x, y) };
  let frame = 0, fitted = false, start = performance.now(), space = false, pan = null, pending = null, gone = false; const fingers = new Map(), inset = () => ({ left: BAND, top: BAND, right: 0, bottom: 0, ...options.insets });

  // ---------- painting ----------
  function draw() { if (!frame && !gone) frame = requestAnimationFrame(now => { frame = 0; render(now); }); }
  function size() {
    const r = canvas.getBoundingClientRect(), k = window.devicePixelRatio || 1, w = Math.round(r.width), h = Math.round(r.height); if (!w || !h) return false;
    if (canvas.width !== Math.round(w * k) || canvas.height !== Math.round(h * k)) { canvas.width = Math.round(w * k); canvas.height = Math.round(h * k); } v.width = w; v.height = h; c.setTransform(canvas.width / w, 0, 0, canvas.height / h, 0, 0); if (!fitted && store.table) fit(false); return true;
  }
  function render(now) {
    if (!store.table || !size()) return; if (pending) { const e = pending; pending = null; tools.move(e.x, e.y, e.e, e.down); }
    const look = p.look = readLook(canvas), t = p.show?.table ?? store.table, level = store.level, analysis = options.overlay?.() ?? null; view.time = now - start;
    const o = { layers: store.layers, units: store.units, over: !!analysis?.over, overlay: analysis && ((c, pass, taken) => { view.pass = pass; view.taken = taken; analysis.draw(c, view, analysis.result); }) };
    p.labels = paint(c, v, t, level, look, o); marks(look, t, level);
    if (store.layers.grid) rulers(c, v, look, store.units, p.mouse.inside ? [p.mouse.x, p.mouse.y] : null); const i = inset(); northArrow(c, look, v.width - i.right - 34, i.top + 48, 17, t[S.NORTH]); scaleBar(c, look, v.width - i.right - 26, v.height - i.bottom - 16, v.scale, store.units, 120, true);
    canvas.style.cursor = pan ? 'grabbing' : space ? 'grab' : p.tag?.bad && p.mouse.down ? 'not-allowed' : p.cursor; if (analysis?.animate && !calm.matches) draw();
  }
  const trace = poly => { c.beginPath(); for (const q of poly) c.lineTo(...v.toScreen(q.x, q.y)); c.closePath(); };
  function mark(t, id, look, strong) {
    const o = HBStore.Find(t, id); if (o < 0) return; const kind = t[o + S.KIND]; c.strokeStyle = look.accent; c.lineWidth = strong ? 1.6 : 1.3; c.fillStyle = fade(look.accent, strong ? 0.16 : 0.08); c.lineJoin = 'round';
    if (kind === S.K_WALL) { c.beginPath(); for (const s of solids(t, t[o + S.LEVEL])) if (s.id === id) { s.poly.forEach((q, i) => i ? c.lineTo(...v.toScreen(q.x, q.y)) : c.moveTo(...v.toScreen(q.x, q.y))); c.closePath(); } c.fillStyle = fade(look.accent, strong ? 0.95 : 0.45); c.fill(); if (strong) c.stroke(); }
    else if (kind === S.K_OPENING) { trace(openingPoly(t, o, 3 / v.scale)); c.fill(); c.stroke(); }
    else if (kind === S.K_FURNITURE || kind === S.K_STAIR) { trace(footprint(t, o, 2 / v.scale)); c.fill(); c.stroke(); }
    else if (kind === S.K_FLOOR) { trace(floorPoly(t, o)); if (strong) { c.fillStyle = fade(look.accent, 0.07); c.fill(); } c.setLineDash([7, 4]); c.stroke(); c.setLineDash([]); }
    else if (kind === S.K_ROOM) { const l = p.labels.find(l => l.tagId === id); if (l) { c.beginPath(); c.roundRect(l.x - l.w / 2 - 6, l.y - l.h / 2 - 4, l.w + 12, l.h + 8, 6); c.fill(); c.stroke(); } }
    else if (kind === S.K_ELECTRICAL && t[o + S.R_TYPE] !== S.EL_CABLE) { const q = devicePlace(t, o, v.scale); c.beginPath(); c.arc(...v.toScreen(q.x, q.y), 11, 0, 7); c.fill(); c.stroke(); }
    else { c.lineWidth = 4; c.beginPath(); c.moveTo(...v.toScreen(t[o + S.X0], t[o + S.Y0])); c.lineTo(...v.toScreen(t[o + S.R_X1], t[o + S.R_Y1])); c.globalAlpha = 0.5; c.stroke(); c.globalAlpha = 1; }
  }
  const chip = (x, y, text, look, { bad = false, left = false } = {}) => {
    const lines = text.split('\n'); c.font = `600 12px ${look.font}`; const w = Math.max(...lines.map(l => c.measureText(l).width)) + 16, h = lines.length * 16 + 8; x = Math.max(BAND + 4, Math.min(v.width - w - 4, left ? x : x - w / 2)); y = Math.max(BAND + 4, Math.min(v.height - h - 4, y));
    c.save(); c.shadowColor = 'rgba(0, 0, 0, 0.25)'; c.shadowBlur = 8; c.shadowOffsetY = 2; c.fillStyle = bad ? look.bad : look.text; c.beginPath(); c.roundRect(x, y, w, h, 6); c.fill(); c.restore(); c.fillStyle = look.bg; c.textAlign = 'left'; c.textBaseline = 'middle'; lines.forEach((l, i) => c.fillText(l, x + 8, y + 12.5 + i * 16));
  };
  /// Everything that is about the hand and not about the house: selection, handles, guides, distances.
  function marks(look, t, level) {
    c.save(); const tool = store.tool.name, going = tools.active || p.show;
    if (tool === 'label' && p.room && !p.tag?.bad) { trace(p.room.poly); c.fillStyle = fade(look.accent, 0.14); c.fill(); c.strokeStyle = look.accent; c.lineWidth = 1.5; c.stroke(); }
    if (store.hover && !store.sel.has(store.hover) && !tools.active && tool === 'select') mark(t, store.hover, look, false); const ids = p.show?.ids.size ? p.show.ids : store.sel; for (const id of ids) mark(t, id, look, true);
    const d = p.show?.draft; if (d) draft(d, look);
    c.strokeStyle = look.accent; c.lineWidth = 1; c.globalAlpha = 0.9; for (const l of p.lines) { const a = v.toScreen(l[0], l[1]), b = v.toScreen(l[2], l[3]); c.beginPath(); c.setLineDash([5, 3]); const n = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, ex = (b[0] - a[0]) / n * 14, ey = (b[1] - a[1]) / n * 14; c.moveTo(a[0] - ex, a[1] - ey); c.lineTo(b[0] + ex, b[1] + ey); c.stroke(); } c.setLineDash([]); c.globalAlpha = 1;
    for (const l of p.dims) dimLine(c, look, ...v.toScreen(l[0], l[1]), ...v.toScreen(l[2], l[3]), fmt(Math.hypot(l[2] - l[0], l[3] - l[1]), store.units), { color: look.accent, chip: true });
    for (const l of p.gaps) dimLine(c, look, ...v.toScreen(l[0], l[1]), ...v.toScreen(l[2], l[3]), '=', { color: look.accent, chip: true });
    p.handles = tool === 'select' && store.sel.size === 1 ? handles(v, t, [...store.sel][0]) : []; if (p.handles.length || (tools.active && p.show?.ids.size === 1 && !d)) sizes(t, [...ids][0], look);
    if (!tools.active || !p.show) for (const h of p.handles) handle(h, look);
    if (p.band) { const a = v.toScreen(p.band.x0, p.band.y1), b = v.toScreen(p.band.x1, p.band.y0); c.fillStyle = fade(look.accent, 0.1); c.strokeStyle = look.accent; c.lineWidth = 1; if (p.band.crossing) c.setLineDash([5, 3]); c.beginPath(); c.rect(Math.round(a[0]) + 0.5, Math.round(a[1]) + 0.5, Math.round(b[0] - a[0]), Math.round(b[1] - a[1])); c.fill(); c.stroke(); c.setLineDash([]); }
    if (p.tape) { const a = v.toScreen(p.tape.a.x, p.tape.a.y), b = v.toScreen(p.tape.b.x, p.tape.b.y), dx = p.tape.b.x - p.tape.a.x, dy = p.tape.b.y - p.tape.a.y; dimLine(c, look, ...a, ...b, fmt(Math.hypot(dx, dy), store.units), { color: look.accent, chip: true }); }
    if (p.tag && going) chip(p.mouse.x + 16, p.mouse.y + 20, p.tag.text, look, { bad: p.tag.bad, left: true }); c.restore();
  }
  function draft(d, look) {
    c.strokeStyle = d.bad ? look.bad : look.accent; c.fillStyle = fade(d.bad ? look.bad : look.accent, 0.12); c.lineWidth = 1.5;
    if (d.type === 'dot') { const [x, y] = v.toScreen(d.x, d.y); c.beginPath(); c.arc(x, y, 4.5, 0, 7); c.fillStyle = d.on ? look.accent : look.bg; c.fill(); c.stroke(); }
    else if (d.type === 'rect') { const a = v.toScreen(Math.min(d.a.x, d.b.x), Math.max(d.a.y, d.b.y)), b = v.toScreen(Math.max(d.a.x, d.b.x), Math.min(d.a.y, d.b.y)); c.setLineDash([6, 4]); c.beginPath(); c.rect(a[0], a[1], b[0] - a[0], b[1] - a[1]); c.fill(); c.stroke(); c.setLineDash([]); for (const q of [d.a, d.b]) draft({ type: 'dot', ...q }, look); }
    else if (d.type === 'line') { c.beginPath(); c.moveTo(...v.toScreen(d.a.x, d.a.y)); c.lineTo(...v.toScreen(d.b.x, d.b.y)); c.setLineDash([6, 4]); c.stroke(); c.setLineDash([]); for (const q of [d.a, d.b]) draft({ type: 'dot', ...q }, look); }
    else if (d.what.name === 'furniture') { const k = d.what, w = (k.width || S.FurnitureSize(k.type, 0)) / 2, h = (k.depth || S.FurnitureSize(k.type, 1)) / 2, r = (d.rot ?? 270) * Math.PI / 180, f = [Math.cos(r), Math.sin(r)]; c.strokeStyle = look.bad; c.fillStyle = fade(look.bad, 0.12); trace([[1, 1], [-1, 1], [-1, -1], [1, -1]].map(([a, b]) => ({ x: d.x + f[0] * h * a - f[1] * w * b, y: d.y + f[1] * h * a + f[0] * w * b }))); c.fill(); c.stroke(); }
  }
  function sizes(t, id, look) {
    const o = HBStore.Find(t, id); if (o < 0) return; const kind = t[o + S.KIND], line = (a, b, off) => dimLine(c, look, ...v.toScreen(a.x, a.y), ...v.toScreen(b.x, b.y), fmt(Math.hypot(b.x - a.x, b.y - a.y), store.units), { off, reach: true, color: look.accent, chip: true });
    // on the side away from the middle, whichever way round the corners come
    const out = (a, b, x, y, off = 15) => { const [ax, ay] = v.toScreen(a.x, a.y), [bx, by] = v.toScreen(b.x, b.y), [mx, my] = v.toScreen(x, y); line(a, b, ((by - ay) * (ax - mx) - (bx - ax) * (ay - my)) > 0 ? off : -off); };
    if (kind === S.K_FURNITURE) { const q = footprint(t, o); if (Math.max(t[o + S.U_W], t[o + S.U_D]) * v.scale < 26) return; out(q[1], q[2], t[o + S.X0], t[o + S.Y0]); out(q[2], q[3], t[o + S.X0], t[o + S.Y0]); }
    else if (kind === S.K_OPENING) { const q = openingPoly(t, o), side = t[o + S.O_HINGE] & 2; line(side ? q[0] : q[1], side ? q[3] : q[2], side ? 14 : -14); }
    else if (kind === S.K_WALL) { const g = graph(t, t[o + S.LEVEL]).edges.filter(e => e.w.id === id); if (!g.length) return; const w = wallOf(t, o), span = [[g[0].a.left, g.at(-1).b.right, 1], [g[0].a.right, g.at(-1).b.left, -1]].map(([a, b, k]) => ({ a, b, k, len: Math.hypot(a.x - b.x, a.y - b.y) })).sort((a, b) => a.len - b.len)[0]; if (w.len * v.scale > 40) line(span.a, span.b, 16 * span.k); }
    else if (kind === S.K_FLOOR) { const q = floorPoly(t, o), x = (q[0].x + q[2].x) / 2, y = (q[0].y + q[2].y) / 2; out(q[0], q[1], x, y); out(q[1], q[2], x, y); }
    else if (kind === S.K_STAIR) { const q = footprint(t, o), x = (q[0].x + q[2].x) / 2, y = (q[0].y + q[2].y) / 2; out(q[0], q[1], x, y); out(q[1], q[2], x, y); }
  }
  function handle(h, look) {
    c.lineWidth = 1.6; c.strokeStyle = look.accent; c.fillStyle = look.bg; c.setLineDash([]); if (h.from) { c.beginPath(); c.moveTo(...h.from); c.lineTo(h.x, h.y); c.stroke(); } c.save(); c.translate(h.x, h.y); c.beginPath();
    if (h.icon) { c.arc(0, 0, 9, 0, 7); c.fill(); c.stroke(); c.lineWidth = 1.4; c.beginPath(); if (h.icon === 'turn') { c.arc(0, 0, 4.2, -2.6, 1.7); c.stroke(); c.beginPath(); c.moveTo(-6.6, -1.2); c.lineTo(-1.6, -1.6); c.lineTo(-4.4, -5.6); c.closePath(); c.fillStyle = look.accent; c.fill(); } else { c.moveTo(-5, -2); c.lineTo(5, -2); c.moveTo(2.2, -4.8); c.lineTo(5, -2); c.moveTo(5, 2); c.lineTo(-5, 2); c.moveTo(-2.2, 4.8); c.lineTo(-5, 2); c.stroke(); } }
    else if (h.bar !== undefined) { c.rotate(h.bar); c.roundRect(-9, -4.5, 18, 9, 4.5); c.fill(); c.stroke(); } else if (h.round) { c.arc(0, 0, 5, 0, 7); c.fill(); c.stroke(); } else { c.rect(-4, -4, 8, 8); c.fill(); c.stroke(); } c.restore();
  }

  // ---------- the view ----------
  function fit(redraw = true) {
    const r = canvas.getBoundingClientRect(); if (r.width && r.height) { v.width = Math.round(r.width); v.height = Math.round(r.height); } if (!v.width || !store.table) return; fitted = true;
    const b = extent(store.table, 0) ?? { x0: -1000, y0: -1000, x1: 11000, y1: 8000 }, i = inset(), dims = store.layers.dims ? 16 + TIER * 3 : 30, w = Math.max(80, v.width - i.left - i.right - dims * 2), h = Math.max(80, v.height - i.top - i.bottom - dims * 2 + 8);
    v.scale = Math.max(0.004, Math.min(0.5, Math.min(w / Math.max(1500, b.x1 - b.x0), h / Math.max(1500, b.y1 - b.y0)))); v.cx = (b.x0 + b.x1) / 2 - (i.left - i.right) / 2 / v.scale; v.cy = (b.y0 + b.y1) / 2 + (i.top - i.bottom) / 2 / v.scale; if (redraw) draw();
  }
  function zoom(factor, x = v.width / 2, y = v.height / 2) { const [a, b] = v.toWorld(x, y); v.scale = Math.max(0.003, Math.min(2, v.scale * factor)); const [px, py] = v.toWorld(x, y); v.cx += a - px; v.cy += b - py; draw(); }

  // ---------- events ----------
  const at = e => { const r = canvas.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; }, off = [], listen = (el, name, fn, more) => { el.addEventListener(name, fn, more); off.push(() => el.removeEventListener(name, fn, more)); };
  const note = (x, y, e, down) => { p.mouse = { x, y, inside: true, down, e: { shiftKey: e.shiftKey, altKey: e.altKey, ctrlKey: e.ctrlKey, metaKey: e.metaKey } }; }, flush = () => { if (pending) { const e = pending; pending = null; tools.move(e.x, e.y, e.e, e.down); } };
  listen(canvas, 'pointerdown', e => {
    if (!store.table) return; const [x, y] = at(e); p.touch = e.pointerType === 'touch'; try { canvas.setPointerCapture(e.pointerId); } catch { /* a made-up event has no pointer to hold */ }
    if (p.touch) { fingers.set(e.pointerId, [x, y]); if (fingers.size === 2) { if (store.tool.name === 'select' || p.mouse.down) tools.reset(); p.mouse.down = false; pending = null; pan = { two: true, ...pinch() }; draw(); return; } if (fingers.size > 2) return; }
    note(x, y, e, true); flush(); if (e.button === 1 || e.button === 2 || space) { pan = { x, y, cx: v.cx, cy: v.cy, button: e.button, far: false }; p.mouse.down = false; draw(); return; } if (e.button) return; if (document.activeElement && document.activeElement !== document.body && document.activeElement !== canvas) document.activeElement.blur?.(); tools.down(x, y, e); draw();
  });
  const pinch = () => { const [a, b] = [...fingers.values()]; return { mx: (a[0] + b[0]) / 2, my: (a[1] + b[1]) / 2, d: Math.hypot(a[0] - b[0], a[1] - b[1]) || 1 }; };
  listen(canvas, 'pointermove', e => {
    if (!store.table) return; const [x, y] = at(e); if (fingers.has(e.pointerId)) fingers.set(e.pointerId, [x, y]);
    if (pan?.two) { if (fingers.size < 2) return; const q = pinch(); zoom(q.d / pan.d, q.mx, q.my); v.cx -= (q.mx - pan.mx) / v.scale; v.cy += (q.my - pan.my) / v.scale; pan = { two: true, ...q }; draw(); return; }
    if (pan) { if (Math.hypot(x - pan.x, y - pan.y) > 4) pan.far = true; if (pan.far) { v.cx = pan.cx - (x - pan.x) / v.scale; v.cy = pan.cy + (y - pan.y) / v.scale; } note(x, y, e, false); draw(); return; }
    note(x, y, e, p.mouse.down); pending = { x, y, e: p.mouse.e, down: p.mouse.down }; draw(); // once per picture is enough
  });
  const lift = e => {
    if (!store.table) return; const [x, y] = at(e), two = pan?.two; fingers.delete(e.pointerId); if (two) { if (!fingers.size) pan = null; p.mouse.inside = false; draw(); return; }
    if (pan) { const was = pan; pan = null; if (!was.far && was.button === 2 && store.tool.name === 'select') { tools.reset(); tools.down(x, y, e); tools.up(x, y, e); } else if (!was.far && was.button === 2) tools.reset(); draw(); return; } // a right click without a drag is a click; while drawing it ends the drawing
    if (!p.mouse.down) return; note(x, y, e, false); flush(); if (e.type === 'pointercancel') tools.reset(); else tools.up(x, y, p.mouse.e); if (p.touch) p.mouse.inside = false; draw();
  };
  listen(canvas, 'pointerup', lift); listen(canvas, 'pointercancel', lift); listen(canvas, 'pointerleave', () => { if (p.mouse.down || pan) return; p.mouse.inside = false; pending = null; tools.leave(); draw(); }); listen(canvas, 'contextmenu', e => e.preventDefault()); listen(canvas, 'auxclick', e => e.preventDefault());
  listen(canvas, 'wheel', e => { if (!store.table) return; e.preventDefault(); const [x, y] = at(e); if (e.altKey && tools.turn(e.deltaY > 0 ? -15 : 15)) { tools.again(); draw(); return; } const d = e.deltaY * (e.deltaMode === 1 ? 33 : e.deltaMode === 2 ? 400 : 1); zoom(Math.exp(-Math.max(-300, Math.min(300, d)) * (e.ctrlKey ? 0.01 : 0.0016)), x, y); }, { passive: false });
  // Keys are the page's. The plan only watches the ones that are held while the mouse works: Space to pan, Shift, Alt and Ctrl
  const held = e => ({ shiftKey: e.shiftKey, altKey: e.altKey, ctrlKey: e.ctrlKey, metaKey: e.metaKey }), typing = e => e.target instanceof Element && e.target.closest('input, textarea, select, button, [contenteditable], dialog');
  for (const name of ['keydown', 'keyup']) listen(window, name, e => {
    if (!store.table) return; if (e.key === ' ') { space = name === 'keydown' && p.mouse.inside && store.tool.name !== 'furniture' && !typing(e); draw(); }
    if (['Shift', 'Alt', 'Control', 'Meta'].includes(e.key) && p.mouse.e) { p.mouse.e = held(e); if (tools.active || p.show) tools.again(); draw(); }
  }, true);
  listen(window, 'blur', () => { space = false; }); listen(calm, 'change', draw); listen(matchMedia('(prefers-color-scheme: dark)'), 'change', draw);
  const eyes = new ResizeObserver(draw); eyes.observe(canvas); const themes = new MutationObserver(draw); for (const el of [document.documentElement, document.body]) themes.observe(el, { attributes: true, attributeFilter: ['data-theme', 'class', 'style'] });
  off.push(on('doc', () => { if (!tools.busy) tools.reset(); draw(); }), on('sel', draw), on('view', () => { if (!tools.busy) tools.reset(); draw(); }), on('tool', () => { if (!tools.busy) tools.reset(); p.cursor = store.tool.name === 'select' ? 'default' : 'crosshair'; tools.again(); draw(); }), on('theme', draw), on('open', () => { fitted = false; fit(); draw(); }));
  let nudged = 0, group = 0;

  // ---------- paper ----------
  /// Paints a level on a sheet with a frame and a title. width and height in the pen's pixels.
  function sheet(pen, width, height, { level = store.level, title = store.name } = {}) {
    const t = store.table, look = { ...PAPER, font: p.look?.font ?? PAPER.font }, b = extent(t, level) ?? { x0: 0, y0: 0, x1: 1000, y1: 1000 }, foot = 58, edge = 20, room = 16 + TIER * 3 + 22, ratio = Math.min((width - 2 * (edge + room)) / (b.x1 - b.x0), (height - foot - 2 * (edge + room)) / (b.y1 - b.y0));
    // a scale people know, when the sheet is A4 or its like: 1:20, 1:50, 1:100. 96 pixels are an inch
    const real = 96 / 25.4, one = [20, 25, 50, 75, 100, 125, 150, 200, 250, 300, 400, 500, 1000].find(n => real / n <= ratio), s = one ? real / one : ratio, w = makeView(width, height, s, (b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2 - foot / 2 / s);
    paint(pen, w, t, level, look, { layers: { ...store.layers, grid: false, dims: true, labels: true }, units: store.units, paper: true });
    pen.strokeStyle = look.text; pen.lineWidth = 1.4; pen.strokeRect(edge, edge, width - edge * 2, height - edge * 2); const y = height - edge - foot; pen.fillStyle = look.bg; pen.fillRect(edge + 1, y, width - edge * 2 - 2, foot - 1); pen.lineWidth = 1; pen.beginPath(); pen.moveTo(edge, y); pen.lineTo(width - edge, y); pen.stroke();
    const all = records(t, S.K_LEVEL).sort((a, b) => t[a + S.LV_ELEV] - t[b + S.LV_ELEV]), n = all.findIndex(o => t[o] === level) + 1; pen.textAlign = 'left'; pen.textBaseline = 'middle'; pen.fillStyle = look.text; pen.font = `600 17px ${look.font}`; pen.fillText(title, edge + 16, y + 21); pen.font = `400 12px ${look.font}`; pen.fillStyle = look.dim; pen.fillText(`Floor plan, level ${n} of ${all.length}${one ? `, scale 1:${one}` : ''}`, edge + 16, y + 42);
    scaleBar(pen, look, width - edge - 260, y + 38, s, store.units, 150); northArrow(pen, look, width - edge - 36, y + 34, 15, t[S.NORTH]);
  }
  const page = o => { const b = extent(store.table, o.level ?? store.level) ?? { x0: 0, y0: 0, x1: 4, y1: 3 }, wide = b.x1 - b.x0 >= b.y1 - b.y0; return wide ? [1123, 794] : [794, 1123]; }; // A4 at 96 pixels an inch

  const plan = {
    ...{ draw, fit, zoom, toScreen: view.toScreen, toWorld: view.toWorld }, get scale() { return v.scale; }, get width() { return v.width; }, get height() { return v.height; }, get time() { return view.time; },
    /// Puts a point of the house in the middle, for findings: plan.look(x, y).
    look(x, y, scale) { v.cx = x; v.cy = y; if (scale) v.scale = scale; draw(); },
    /// Moves the selection by mm, for the arrow keys. Steps in quick succession undo together.
    nudge(dx, dy) { const now = performance.now(); if (now - nudged > 1200 || !store.undo.length || store.undo.at(-1).group !== group) group = newGroup(); nudged = now; return tools.nudge(dx, dy, group); },
    rotateSelection(by = 90) { return tools.rotate(by); }, deleteSelection: () => tools.remove(), duplicateSelection: () => tools.copy(),
    /// A key while something is being drawn: figures give a wall its length, Enter builds it, Backspace takes one back. True when it was used,
    /// the page asks this before its own keys, so 1, 2, 3 and 0 keep their meaning otherwise.
    key(e) { if (e.ctrlKey || e.metaKey) return false; const did = tools.key(e); if (did) { tools.again(); draw(); } return did; },
    /// Esc: ends what is going on. False when there was nothing to end.
    cancel() { const did = tools.cancel(); draw(); return did; },
    /// The open level as an SVG drawing on an A4 sheet, with dimensions and a title. o may name another level or title.
    toSvg(o = {}) { const [w, h] = page(o), pen = new SvgPen(w, h, document.createElement('canvas').getContext('2d')); sheet(pen, w, h, o); return pen.toString([w / 96 * 25.4, h / 96 * 25.4].map(n => n.toFixed(1))); },
    /// The same as a PNG, a promise of a Blob. dots: pixels per inch.
    toPng(o = {}) { const [w, h] = page(o), k = (o.dots ?? 300) / 96, el = document.createElement('canvas'); el.width = Math.round(w * k); el.height = Math.round(h * k); const pen = el.getContext('2d'); pen.scale(k, k); sheet(pen, w, h, o); return new Promise((ok, no) => el.toBlob(b => b ? ok(b) : no(new Error('The picture is too large for this browser.')), 'image/png')); },
    destroy() { gone = true; cancelAnimationFrame(frame); eyes.disconnect(); themes.disconnect(); for (const f of off) f(); off.length = 0; canvas.style.cursor = ''; },
  };
  canvas.style.touchAction = 'none'; draw(); return plan;
}
