// Small pictures of things for the library and the menus, drawn from the real shapes of HBProps, a few at a time while the page is idle.
import * as THREE from 'three';
import * as K from '../kernel.js';
const { HBSchema: S, HBStore, HBGeom: G, HBProps: P, HBEdit } = K, N = G.BSTRIDE, PX = 144;

let gl = null, dead = false; const made = new Map(), queue = [], parts = new Int32Array(N * 1200);
function studio() {
  const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true }); renderer.setSize(PX, PX, false); renderer.setClearColor(0, 0);
  const scene = new THREE.Scene(), group = new THREE.Group(), camera = new THREE.OrthographicCamera(-1, 1, 1, -1, -60, 60), sun = new THREE.DirectionalLight(0xffffff, 2); sun.position.set(4, 7, 5); scene.add(group, sun, new THREE.HemisphereLight(0xffffff, 0x86958f, 2.1));
  const shapes = { [G.BAR]: new THREE.BoxGeometry(1, 1, 1), [G.ROD]: new THREE.CylinderGeometry(0.5, 0.5, 1, 14), [P.OVAL]: new THREE.CylinderGeometry(0.5, 0.5, 1, 28), [P.SOFT]: soft(), [P.BALL]: new THREE.SphereGeometry(0.5, 20, 14), [P.TAPER]: new THREE.CylinderGeometry(0.32, 0.5, 1, 24) };
  return { renderer, scene, group, camera, shapes, mats: new Map() };
}
function soft() { const g = new THREE.BoxGeometry(1, 1, 1, 6, 6, 6), p = g.attributes.position, v = new THREE.Vector3(), c = new THREE.Vector3(), r = 0.12; for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i); c.copy(v).clampScalar(-0.5 + r, 0.5 - r); v.sub(c); if (v.lengthSq()) v.setLength(r); v.add(c); p.setXYZ(i, v.x, v.y, v.z); } g.computeVertexNormals(); return g; }
function material(m) { if (!gl.mats.has(m)) gl.mats.set(m, new THREE.MeshStandardMaterial({ color: P.Colour(m), roughness: 0.8, ...(m === G.M_GLASS ? { transparent: true, opacity: 0.45, depthWrite: false } : P.Glows(m) ? { emissive: P.Colour(m), emissiveIntensity: 0.5 } : {}) })); return gl.mats.get(m); }
const v3 = (x, y, z) => new THREE.Vector3(x / 1000, z / 1000, -y / 1000);

/// A house of one thing: { type, style, width, depth, height } of furniture, or { opening, style, hinge } in a piece of wall.
function solids(w) {
  const t = HBStore.Create(6, 0, 100), back = HBEdit.NewBatch(4), put = (kind, level, fields) => { const ops = HBEdit.NewBatch(1), r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, kind, level); ops.set(fields, r + S.F); if (HBEdit.Apply(t, ops, back)) return 0; return ops[2]; };
  const level = put(S.K_LEVEL, 0, [0, 2440, 300]); let id;
  if (w.opening === undefined) id = put(S.K_FURNITURE, level, [0, 0, 270, w.type, w.width, w.depth, w.height, w.style ?? 0]);
  else { const T = K.HBTools, wide = w.width ?? T.OpeningSize(w.opening, 0), wall = put(S.K_WALL, level, [0, 0, wide + 200, 0, 2440, 115, w.opening ? 1 : 0]); id = put(S.K_OPENING, level, [wall, 100, wide, w.height ?? T.OpeningSize(w.opening, 1), w.sill ?? T.OpeningSize(w.opening, 2), w.opening, w.hinge ?? 0, w.style ?? 0]); }
  return id ? P.RecordParts(t, HBStore.Find(t, id), parts, 0) : 0;
}
function draw(what) {
  gl ??= studio(); const { renderer, scene, group, camera, shapes } = gl; for (const c of [...group.children]) group.remove(c);
  const n = solids(what), box = new THREE.Box3(), up = new THREE.Vector3(0, 1, 0);
  for (let i = 0; i < n; i++) {
    const p = i * N, b = parts, rod = b[p] === G.ROD, a = v3(b[p + 3], b[p + 4], rod ? b[p + 5] : 0), e = v3(b[p + 6], b[p + 7], rod ? b[p + 8] : 0), d = e.clone().sub(a), len = d.length(), w = Math.max(rod ? 14 : 1, b[p + 9]) / 1000, high = (b[p + 8] - b[p + 5]) / 1000, m = new THREE.Mesh(shapes[b[p]] ?? shapes[G.BAR], material(b[p + 10]));
    m.position.copy(a).add(e).multiplyScalar(0.5); if (rod) { m.quaternion.setFromUnitVectors(up, len ? d.divideScalar(len) : up); m.scale.set(w, len, w); } else { m.position.y = (b[p + 5] + b[p + 8]) / 2000; m.rotation.y = len ? Math.atan2(-d.z, d.x) : 0; m.scale.set(len, high, w); }
    group.add(m); m.updateMatrixWorld(); box.expandByObject(m);
  }
  if (!n) return ''; const mid = box.getCenter(new THREE.Vector3()); camera.position.set(mid.x + 4, mid.y + 4.2, mid.z + 7); if (what.opening !== undefined) camera.position.set(mid.x + 3.5, mid.y + 1.6, mid.z + 7); camera.lookAt(mid); camera.updateMatrixWorld(); let r = 0, u = 0; const q = new THREE.Vector3();
  for (let k = 0; k < 8; k++) { q.set(k & 1 ? box.max.x : box.min.x, k & 2 ? box.max.y : box.min.y, k & 4 ? box.max.z : box.min.z).applyMatrix4(camera.matrixWorldInverse); r = Math.max(r, Math.abs(q.x)); u = Math.max(u, Math.abs(q.y)); }
  const s = Math.max(r, u, 0.05) * 1.06; camera.left = camera.bottom = -s; camera.right = camera.top = s; camera.updateProjectionMatrix(); renderer.render(scene, camera); return renderer.domElement.toDataURL();
}
const seen = typeof IntersectionObserver === 'function' ? new IntersectionObserver(list => { for (const e of list) if (e.isIntersecting) { seen.unobserve(e.target); want(e.target); } }, { rootMargin: '160px' }) : null;
function want(img) { const has = made.get(img.key); if (has) return void (img.src = has); queue.push(img); if (queue.length === 1) later(); }
const later = () => window.requestIdleCallback ? requestIdleCallback(work, { timeout: 200 }) : setTimeout(work, 16);
function work() {
  const until = performance.now() + 10;
  while (queue.length && performance.now() < until) { const img = queue.shift(); let url = made.get(img.key); if (url === undefined && !dead) { try { url = draw(img.what); } catch { dead = !gl; url = ''; } made.set(img.key, url); } if (url) img.src = url; }
  if (queue.length) later();
}
/// An <img> that gets its picture once it is about to be seen.
export function picture(what) { const img = new Image(); img.alt = ''; img.className = 'thumb'; img.draggable = false; img.what = what; img.key = JSON.stringify(what); const has = made.get(img.key); if (has) img.src = has; else if (seen) seen.observe(img); else want(img); return img; }
