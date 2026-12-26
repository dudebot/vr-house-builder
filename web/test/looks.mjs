// Draws every look of every piece, door and window: as one sees it standing in front of it, and its plan symbol below.
// node looks.mjs [group ...] writes out/looks/GROUP.png to look at. `hb looks` checks the numbers; this is for the eye.
import { build } from 'esbuild';
import { mkdirSync, writeFileSync } from 'node:fs';
import { root, chromium } from './drive.mjs';

/// Runs in the page.
function draw(THREE, K, only, floor) {
  const { HBSchema: S, HBGeom: G, HBProps: P, HBCatalog: C, HBSymbol: Y, HBTools: T } = K, N = G.BSTRIDE, W = 250, H = 230, PLAN = 170, sheets = {};
  const soft = () => { const g = new THREE.BoxGeometry(1, 1, 1, 6, 6, 6), p = g.attributes.position, v = new THREE.Vector3(), c = new THREE.Vector3(), r = 0.13; for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i); c.copy(v).clampScalar(r - 0.5, 0.5 - r); v.sub(c); if (v.lengthSq()) v.setLength(r); v.add(c); p.setXYZ(i, v.x, v.y, v.z); } g.computeVertexNormals(); return g; };
  const shapes = []; shapes[G.BAR] = new THREE.BoxGeometry(1, 1, 1); shapes[G.ROD] = new THREE.CylinderGeometry(0.5, 0.5, 1, 16); shapes[P.OVAL] = new THREE.CylinderGeometry(0.5, 0.5, 1, 20); shapes[P.SOFT] = soft(); shapes[P.BALL] = new THREE.SphereGeometry(0.5, 16, 10); shapes[P.TAPER] = new THREE.CylinderGeometry(0.31, 0.5, 1, 16);
  const mats = {}, mat = m => mats[m] ??= P.Glows(m) ? new THREE.MeshBasicMaterial({ color: P.Colour(m) }) : new THREE.MeshStandardMaterial({ color: P.Colour(m), roughness: 0.8, ...(m === G.M_GLASS ? { transparent: true, opacity: 0.4, depthWrite: false } : {}) });
  const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true }); renderer.setSize(W, H);
  const scene = new THREE.Scene(), g = new THREE.Group(), cam = new THREE.PerspectiveCamera(32, W / H, 0.05, 60), sun = new THREE.DirectionalLight(0xffffff, 1.9); scene.background = new THREE.Color(0xe9ecec); sun.position.set(3, 6, 4); scene.add(g, new THREE.HemisphereLight(0xffffff, 0x9aa5a8, 2), sun);
  const add = (b, p, up) => {
    const m = new THREE.Mesh(shapes[b[p]], mat(b[p + 10])), a = new THREE.Vector3(b[p + 3], b[p + 5] + up, -b[p + 4]), e = new THREE.Vector3(b[p + 6], b[p + 8] + up, -b[p + 7]), d = e.clone().sub(a), q = new THREE.Vector3(0, 1, 0); m.position.copy(a).add(e).multiplyScalar(0.0005);
    if (b[p] === G.ROD) { m.scale.set(b[p + 9] / 1000, d.length() / 1000, b[p + 9] / 1000); if (d.lengthSq()) m.quaternion.setFromUnitVectors(q, d.normalize()); }
    else { m.scale.set(Math.hypot(d.x, d.z) / 1000, d.y / 1000, b[p + 9] / 1000); m.rotation.y = Math.atan2(-d.z, d.x); }
    if (b[p + 10] === G.M_GLASS) m.renderOrder = 2; g.add(m);
  };
  const INK = '#26323a', FILL = [null, '#ffffff', '#dfe8ee', '#4a565e', '#cfe7f2', '#d9eef6', '#ecdcc3', '#bcd9b4'];
  const plan = (x, q, n, cx, cy, k) => {
    x.save(); x.translate(cx, cy); let open = false;
    const at = (a, b) => [b * k, a * k]; // the front of the piece looks down the sheet
    for (let i = 0; i < n; i++) {
      const p = i * Y.STRIDE, [op, x0, y0, x1, y1, r, a0, a1, tone] = q.slice(p, p + 9), pen = tone & 7, fill = tone >> 3, A = at(x0, y0), B = at(x1, y1);
      x.lineWidth = pen === Y.PEN_HEAVY ? 2.4 : pen === Y.PEN_NORMAL ? 1.4 : 0.7; x.setLineDash(pen === Y.PEN_DASHED ? [5, 3] : []); x.strokeStyle = INK;
      if (op === Y.TEXT) { x.fillStyle = INK; x.font = `600 ${Math.max(7, r * k)}px sans-serif`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(Y.Label(a0), ...A); continue; }
      if (!(op === Y.POINT && open)) x.beginPath();
      if (op === Y.LINE) { x.moveTo(...A); x.lineTo(...B); } else if (op === Y.RECT) { const w = Math.abs(B[0] - A[0]), h = Math.abs(B[1] - A[1]); x.roundRect(Math.min(A[0], B[0]), Math.min(A[1], B[1]), w, h, Math.min(r * k, w / 2, h / 2)); }
      else if (op === Y.OVAL) x.ellipse(A[0], A[1], y1 * k, x1 * k, 0, 0, 7); else if (op === Y.ARC) { for (let s = 0; s <= 24; s++) { const w = (a0 + (a1 - a0) * s / 24) * Math.PI / 180; x.lineTo(...at(x0 + Math.cos(w) * r, y0 + Math.sin(w) * r)); } }
      else { if (open) x.lineTo(...A); else x.moveTo(...A); open = r !== 1; if (open) continue; x.closePath(); }
      if (fill) { x.fillStyle = FILL[fill]; x.fill(); } if (pen) x.stroke();
    }
    x.restore();
  };
  const things = []; for (let s = 0; s < C.Groups(); s++) for (let t = 0; t < S.FURNITURE_TYPES; t++) if (C.Group(t) === s) for (let l = 0; l < C.Styles(t); l++) things.push({ sheet: C.GroupName(s).split(' ')[0], kind: S.K_FURNITURE, t, l, size: [0, 1, 2].map(i => C.SizeOf(t, l, i)), name: C.Name(t), look: C.StyleName(t, l) });
  for (let t = 0; t < 5; t++) for (let l = 0; l < C.OpeningStyles(t); l++) things.push({ sheet: t === S.OP_WINDOW ? 'Windows' : 'Doors', kind: S.K_OPENING, t, l, size: [C.OpeningSizeOf(t, l, 0), 140, C.OpeningSizeOf(t, l, 1)], sill: C.OpeningSizeOf(t, l, 2), name: ['Door', 'Front door', 'Back door', 'Window', 'Doorway'][t], look: C.OpeningStyleName(t, l) });
  const q = new Int32Array(Y.STRIDE * Y.MAX), b = new Int32Array(N * P.MAX_PARTS), s = new Int32Array(P.SHAPE);
  for (const name of new Set(things.map(e => e.sheet))) {
    if (only.length && !only.includes(name)) continue;
    const list = things.filter(e => e.sheet === name), cols = 7, c = document.createElement('canvas'), x = c.getContext('2d'); c.width = cols * W; c.height = Math.ceil(list.length / cols) * (H + PLAN + 26); x.fillStyle = '#fff'; x.fillRect(0, 0, c.width, c.height);
    list.forEach((e, i) => {
      const [w, d, h] = e.size, X = i % cols * W, y0 = Math.floor(i / cols) * (H + PLAN + 26), wall = e.kind === S.K_OPENING; s.set([e.kind, e.t, w, d, h, wall ? (e.t < 3 ? 2 : 0) + e.l * 4 : e.l]);
      g.clear(); const n = P.Parts(s, b), up = wall ? e.sill : C.MountOf(e.t, e.l, h, 2440); let lo = 1e9, hi = -1e9; for (let k = 0; k < n; k++) { add(b, k * N, up); lo = Math.min(lo, b[k * N + 5], b[k * N + 8]); hi = Math.max(hi, b[k * N + 5], b[k * N + 8]); }
      const bar = (y1, y2, z1, z2) => add([0, 0, 0, -d / 2, (y1 + y2) / 2, z1, d / 2, (y1 + y2) / 2, z2, y2 - y1, G.M_INTERIOR], 0, 0); if (wall) { bar(-w / 2 - 350, -w / 2, 0, 2440); bar(w / 2, w / 2 + 350, 0, 2440); if (up) bar(-w / 2, w / 2, 0, up); if (up + h < 2440) bar(-w / 2, w / 2, up + h, 2440); }
      const f = new THREE.Mesh(floor ??= new THREE.PlaneGeometry(30, 30), mats.floor ??= new THREE.MeshStandardMaterial({ color: 0xcdbb9d })); f.rotation.x = -Math.PI / 2; f.position.y = -0.002; g.add(f);
      const mid = ((wall ? 1080 : up) + (wall ? 0 : (lo + hi) / 2)) / 1000, r = Math.max(0.35, Math.hypot(w, d * 0.8, wall ? 2300 : hi - lo) / 2000), far = r / Math.sin(16 * Math.PI / 180) * 1.02, eye = Math.max(mid + 0.12 * far, Math.min(1.65, mid + far * 0.45)), side = e.t === S.FU_DESK && !wall ? -1 : 1, flat = Math.sqrt(Math.max(0.1, far * far - (eye - mid) ** 2));
      cam.position.set(side * flat * 0.84, eye, flat * 0.54); cam.lookAt(0, mid, 0); renderer.render(scene, cam); x.drawImage(renderer.domElement, X, y0, W, H);
      const m = Y.Draw(e.kind, e.t, e.l, w, d, wall && e.t < 3 ? 2 : 0, q); let ex = d / 2, ey = w / 2; for (let k = 0; k < m; k++) if (q[k * 9] === Y.ARC) ex = Math.max(ex, q[k * 9 + 5]); if (wall) ey += 150;
      const k = Math.min((PLAN - 24) / (ex + d / 2 + 60 + (e.t === 3 && wall ? 500 : 0)), (W - 40) / (ey * 2 + 60)); if (wall) { x.fillStyle = '#555'; const cy = y0 + H + 14 + d * k / 2; for (const u of [-1, 1]) x.fillRect(X + W / 2 + (u < 0 ? -(w / 2 + 300) * k : w / 2 * k), cy - d * k / 2, 300 * k, d * k); plan(x, q, m, X + W / 2, cy, k); } else plan(x, q, m, X + W / 2, y0 + H + PLAN / 2, k * 0.86);
      x.fillStyle = '#111'; x.font = '600 13px sans-serif'; x.textAlign = 'center'; x.textBaseline = 'alphabetic'; x.fillText(`${e.name}: ${e.look}`, X + W / 2, y0 + H + PLAN + 14); x.fillStyle = '#667'; x.font = '11px sans-serif'; x.textAlign = 'right'; x.fillText(`${n}`, X + W - 6, y0 + 14); x.strokeStyle = '#ccd'; x.lineWidth = 1; x.setLineDash([]); x.strokeRect(X + 0.5, y0 + 0.5, W, H + PLAN + 26);
    });
    sheets[name] = c.toDataURL('image/png');
  }
  return sheets;
}

const dir = root + 'out/looks'; mkdirSync(dir, { recursive: true });
const { outputFiles } = await build({ stdin: { contents: `import * as THREE from 'three'; import * as K from './kernel.js'; window.looks = only => (${draw})(THREE, K, only);`, resolveDir: root + 'web' }, bundle: true, write: false, format: 'iife', logLevel: 'warning' });
const args = ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'], browser = await chromium.launch({ args }).catch(() => chromium.launch({ channel: 'chrome', args })).catch(() => chromium.launch({ channel: 'msedge', args }));
const page = await browser.newPage(); page.on('pageerror', e => { console.error(e.message); process.exitCode = 1; });
await page.addScriptTag({ content: outputFiles[0].text });
for (const [name, url] of Object.entries(await page.evaluate(only => looks(only), process.argv.slice(2)))) { writeFileSync(`${dir}/${name}.png`, Buffer.from(url.split(',')[1], 'base64')); console.log(`out/looks/${name}.png`); }
await browser.close();
