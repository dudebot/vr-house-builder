// Everything three.js: cameras, drawing the house, ghosts, marks, what the pointer hits.
import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import * as K from '../kernel.js';
import { records } from '../layout.js';
const { HBSchema: S, HBStore, HBGeom: G, HBFrame, HBTools: T, HBEdit } = K, P = K.HBProps;

export const renderer = new THREE.WebGLRenderer({ antialias: true });
renderer.setPixelRatio(Math.min(2, devicePixelRatio)); document.body.prepend(renderer.domElement);
export const el = renderer.domElement;
export const scene = new THREE.Scene(); scene.background = new THREE.Color(0xcfdde2);
const persp = new THREE.PerspectiveCamera(45, 1, 0.5, 300), ortho = new THREE.OrthographicCamera(-1, 1, 1, -1, -100, 300), eye = new THREE.PerspectiveCamera(60, 1, 0.05, 300);
eye.rotation.order = 'YXZ';
export const S3 = { view: '3d', camera: persp, dirty: true };
export const controls = new OrbitControls(persp, el); controls.maxPolarAngle = Math.PI * 0.49; controls.enableZoom = false; controls.enableDamping = false;
controls.mouseButtons = { LEFT: null, MIDDLE: THREE.MOUSE.PAN, RIGHT: THREE.MOUSE.ROTATE }; controls.addEventListener('change', () => { S3.dirty = true; });
scene.add(new THREE.HemisphereLight(0xffffff, 0x8d9aa0, 2.1)); const sun = new THREE.DirectionalLight(0xffffff, 1.7); sun.position.set(-8, 20, 11); scene.add(sun);
const ground = new THREE.Mesh(new THREE.PlaneGeometry(60, 60), new THREE.MeshBasicMaterial({ color: 0xb9ccb4 })); ground.rotation.x = -Math.PI / 2; ground.position.y = -0.32; scene.add(ground);
const lines = new THREE.GridHelper(60, 60, 0x8fa8a0, 0xa9bdb0); lines.position.y = -0.02; lines.material.transparent = true; lines.material.opacity = 0.7; lines.material.depthWrite = false; scene.add(lines);
const world = new THREE.Group(), marks = new THREE.Group(), ghosts = new THREE.Group(); scene.add(world, marks, ghosts);

export const v3 = (x, y, z) => new THREE.Vector3(x / 1000, z / 1000, -y / 1000);
const cube = new THREE.BoxGeometry(1, 1, 1), tube = new THREE.CylinderGeometry(0.5, 0.5, 1, 12);
// Shapes by number. HBProps adds some; each fills a bar's footprint line, width and height.
const ball = new THREE.SphereGeometry(0.5, 20, 14), SHAPES = []; SHAPES[G.BAR] = cube; SHAPES[G.ROD] = tube;
for (const [n, g] of [['OVAL', new THREE.CylinderGeometry(0.5, 0.5, 1, 28)], ['SOFT', softBox()], ['BALL', ball], ['TAPER', new THREE.CylinderGeometry(0.32, 0.5, 1, 24)]]) { const k = G[n] ?? P?.[n]; if (k !== undefined) SHAPES[k] = g; }
function softBox() { const g = new THREE.BoxGeometry(1, 1, 1, 6, 6, 6), p = g.attributes.position, v = new THREE.Vector3(), c = new THREE.Vector3(), r = 0.12; for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i); c.copy(v).clampScalar(-0.5 + r, 0.5 - r); v.sub(c); if (v.lengthSq()) v.setLength(r); v.add(c); p.setXYZ(i, v.x, v.y, v.z); } g.computeVertexNormals(); return g; }

const MAT = {};
const SERVICE = new Set([G.M_CABLE, G.M_COLD, G.M_HOT, G.M_DRAIN, G.M_VENT]), DEVICE = new Set([G.M_DEVICE, G.M_LIGHT, G.M_PANEL]), WOOD = new Set([G.M_STUD, G.M_HEADER, G.M_PLATE]);
const TONE = { [G.M_INTERIOR]: 0xf3efe6, [G.M_EXTERIOR]: 0xd9cdb8, [G.M_FLOOR]: 0xb9a88f, [G.M_STAIR]: 0xa98d68, [G.M_GLASS]: 0x9fd0e6, [G.M_DOOR]: 0x9c7a55, [G.M_ENTRY]: 0xb23a2e, [G.M_FURNITURE]: 0x8aa0a8, [G.M_CABLE]: 0xe0a800, [G.M_DEVICE]: 0xf6f3ea, [G.M_LIGHT]: 0xfff3b0, [G.M_PANEL]: 0x59636b, [G.M_COLD]: 0x2b7bd6, [G.M_HOT]: 0xd6402b, [G.M_DRAIN]: 0x4a4f57, [G.M_VENT]: 0x8f7bc0, [G.M_STUD]: 0xe3c48f, [G.M_HEADER]: 0xcf9247, [G.M_PLATE]: 0xd6b076 };
function material(m, faint) {
  const key = m + (faint ? 'f' : ''); if (MAT[key]) return MAT[key];
  const o = { color: P?.Colour ? P.Colour(m) : TONE[m] ?? 0x8aa0a8, roughness: 0.85 };
  if (SERVICE.has(m) || m === G.M_LIGHT) { o.emissive = o.color; o.emissiveIntensity = 0.35; }
  if (m === G.M_GLASS) Object.assign(o, { transparent: true, opacity: 0.45, depthWrite: false });
  if (faint) Object.assign(o, { transparent: true, opacity: m === G.M_FLOOR ? 0.35 : 0.13, depthWrite: false });
  return MAT[key] = new THREE.MeshStandardMaterial(o);
}
export function matrixOf(b, p, grow = 0) {
  const a = v3(b[p + 3], b[p + 4], 0), e = v3(b[p + 6], b[p + 7], 0), z0 = b[p + 5] / 1000, z1 = b[p + 8] / 1000, w = (b[p] === G.ROD ? Math.max(20, b[p + 9]) : b[p + 9]) / 1000 + grow;
  const m = new THREE.Matrix4(), q = new THREE.Quaternion();
  if (b[p] !== G.ROD) {
    const d = e.clone().sub(a), len = d.length(); q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), len ? Math.atan2(-d.z, d.x) : 0);
    return m.compose(a.add(e).multiplyScalar(0.5).setY((z0 + z1) / 2), q, new THREE.Vector3(len + grow, z1 - z0 + grow, w));
  }
  a.y = z0; e.y = z1; const d = e.clone().sub(a), len = d.length(); q.setFromUnitVectors(new THREE.Vector3(0, 1, 0), len ? d.divideScalar(len) : new THREE.Vector3(0, 1, 0));
  return m.compose(a.add(e).multiplyScalar(0.5), q, new THREE.Vector3(w, len, w));
}

// ---------- the house ----------
const N = G.BSTRIDE, boxes = new Int32Array(N * 20000), members = new Int32Array(HBFrame.MSTRIDE * 1000), info = new Int32Array(HBFrame.INFO);
let picks = [];
export const parts = (t, o, b, n) => P?.RecordParts ? P.RecordParts(t, o, b, n) : G.RecordBoxes(t, o, b, n);
export function levelsUpTo(t, level) { const z = G.Elevation(t, level); return records(t, S.K_LEVEL).filter(o => t[o + S.LV_ELEV] <= z).map(o => t[o]); }
function fill(group, b, n, look, grow = 0) {
  const sets = new Map();
  for (let i = 0; i < n; i++) { const p = i * N, key = b[p + G.B_MAT] * 16 + b[p]; if (!sets.has(key)) sets.set(key, []); sets.get(key).push(p); }
  for (const [key, list] of sets) { const [mt, order] = look(key >> 4), mesh = new THREE.InstancedMesh(SHAPES[key & 15] ?? cube, mt, list.length); mesh.frustumCulled = false; mesh.renderOrder = order; list.forEach((p, i) => mesh.setMatrixAt(i, matrixOf(b, p, grow))); mesh.userData.ids = list.map(p => [b[p + 1], b[p + 2]]); group.add(mesh); }
}
const clear = g => { for (const c of [...g.children]) { g.remove(c); c.dispose?.(); } };
/// show: { inside, studs, all }: see through walls, framing, levels above too
export function build(t, level, show) {
  S3.dirty = true; clear(world);
  const lv = show.all ? records(t, S.K_LEVEL).map(o => t[o]) : levelsUpTo(t, level); let n = 0;
  for (let i = 0; i < t[S.COUNT]; i++) { const o = HBStore.At(i); if (lv.includes(t[o + 2])) n = parts(t, o, boxes, n); }
  if (show.studs) for (const o of records(t, S.K_WALL)) if (lv.includes(t[o + 2])) n = HBFrame.StudBoxes(t, o, members, HBFrame.FrameWall(t, o, members, info), boxes, n);
  // from above the plan is cut at 1.2 m, like a drawn one, so doors and windows show
  const top = G.Elevation(t, level) + 1200, cut = S3.view === 'top' && !show.inside;
  const slice = (n, all) => { let keep = 0; for (let i = 0; i < n; i++) { const p = i * N, k = boxes[p + G.B_KIND]; if (all && SERVICE.has(boxes[p + G.B_MAT]) && !show.inside) continue; if (cut && k !== S.K_FURNITURE && k !== S.K_FLOOR && k !== S.K_STAIR) { if (boxes[p + 5] >= top) continue; if (boxes[p] === G.BAR) boxes[p + 8] = Math.min(boxes[p + 8], top); } boxes.copyWithin(keep * N, p, p + N); keep++; } return keep; };
  const see = show.inside || show.studs, solid = m => see && !SERVICE.has(m) && !DEVICE.has(m) && !WOOD.has(m);
  fill(world, boxes, slice(n, true), m => [material(m, solid(m)), solid(m) || m === G.M_GLASS ? 2 : 0]);
  // what the pointer can hit: one plain box per solid of this level, like the colliders in the world
  n = 0; for (let i = 0; i < t[S.COUNT]; i++) { const o = HBStore.At(i), k = t[o + 1]; if (t[o + 2] === level && (show.inside || !(k === S.K_PLUMBING || (k === S.K_ELECTRICAL && t[o + S.R_TYPE] === S.EL_CABLE)))) n = G.RecordBoxes(t, o, boxes, n); }
  const g = new THREE.Group(); fill(g, boxes, slice(n), () => [material(0), 0]); picks = g.children;
}

// ---------- pointing ----------
const ray = new THREE.Raycaster(), at2 = new THREE.Vector2(), plane = new THREE.Plane(), hitAt = new THREE.Vector3();
export function aim(cx, cy) { S3.camera.updateMatrixWorld(); at2.set(cx / innerWidth * 2 - 1, 1 - cy / innerHeight * 2); ray.setFromCamera(at2, S3.camera); }
const far = d => d > (S3.view === 'top' ? 260 : 60);
/// Plan point where the beam meets a level plane z mm above plan zero, or null.
export function onPlane(z) { plane.normal.set(0, 1, 0); plane.constant = -z / 1000; const p = ray.ray.intersectPlane(plane, hitAt); if (!p) return null; const d = p.distanceTo(ray.ray.origin); return far(d) ? null : { x: p.x * 1000, y: -p.z * 1000, dist: d }; }
/// Where the beam meets an upright plane through (x, y) with plan normal (nx, ny).
export function onUpright(x, y, nx, ny) { plane.setFromNormalAndCoplanarPoint(new THREE.Vector3(nx, 0, -ny), v3(x, y, 0)); const p = ray.ray.intersectPlane(plane, hitAt); return p && !far(p.distanceTo(ray.ray.origin)) ? { x: p.x * 1000, y: -p.z * 1000, z: p.y * 1000, dist: p.distanceTo(ray.ray.origin) } : null; }
export const slope = () => ray.ray.direction.y;
/// A thing grabbed with a nearly level beam: the beam is tilted down so that it meets the thing's foot, and that tilt is kept.
/// Looking up then pushes the thing away and looking down pulls it near, at any height it was grabbed.
export function footOf(x, y, z) { const o = ray.ray.origin, h = Math.hypot(x / 1000 - o.x, -y / 1000 - o.z), d = ray.ray.direction; return { z, tilt: Math.atan2(o.y - z / 1000, h) + Math.asin(d.y) }; }
export function onFoot(f) { const o = ray.ray.origin, d = ray.ray.direction, down = Math.min(1.5, Math.max(0.03, f.tilt - Math.asin(d.y))), r = (o.y - f.z / 1000) / Math.tan(down), l = Math.hypot(d.x, d.z) || 1; if (r > 40) return null; return { x: (o.x + d.x / l * r) * 1000, y: -(o.z + d.z / l * r) * 1000 }; }
export function hits(t, level) {
  const z0 = G.Elevation(t, level), out = [], m = new THREE.Matrix4();
  for (const h of ray.intersectObjects(picks, false)) { const [kind, id] = h.object.userData.ids[h.instanceId]; if (HBStore.Find(t, id) < 0) continue; h.object.getMatrixAt(h.instanceId, m); const nrm = h.face.normal.clone().transformDirection(m); out.push({ kind, id, x: h.point.x * 1000, y: -h.point.z * 1000, z: h.point.y * 1000 - z0, dist: h.distance, top: Math.abs(nrm.y) > 0.7 }); }
  return out;
}
export function screen(t, level, x, y, z = 0) { S3.camera.updateMatrixWorld(); const p = v3(x, y, z + G.Elevation(t, level)).project(S3.camera); return [(p.x + 1) / 2 * innerWidth, (1 - p.y) / 2 * innerHeight, p.z]; }

/// Tiles in a row standing in the world, facing the camera, 6 degrees above the point the beam goes through (below it when there is no room above).
/// Sizes are mm at `at` mm from the eye and grow with the distance, so they always look the same. [DECISIONS 18 A]
export function billboard(spot, n, wide, high, gap, at, dist) {
  const c = S3.camera, e = c.matrixWorld.elements, d = ray.ray.direction.clone(), o = ray.ray.origin.clone(), deg6 = Math.tan(6 * Math.PI / 180), R = new THREE.Vector3(e[0], e[1], e[2]).normalize(), U = new THREE.Vector3(e[4], e[5], e[6]).normalize(); let C, k, px; // k: metres for one mm of tile, px: pixels for one metre
  if (c.isOrthographicCamera) { px = innerWidth / (c.right - c.left); k = 0.35 / px; C = o.addScaledVector(d, 50); } // 110 pixels wide
  else { const D = (S3.view === 'walk' ? at / 1000 : dist) * -(d.x * e[8] + d.y * e[9] + d.z * e[10]); k = D / at; px = innerHeight / 2 / Math.tan(c.fov * Math.PI / 360) / D; C = o.addScaledVector(d, S3.view === 'walk' ? at / 1000 : dist); } // square to the picture, D deep
  const lift = c.isOrthographicCamera ? 105 / px : deg6 * at * k, row = (n * wide + (n - 1) * gap) * k, below = spot[1] - (lift + high * k / 2) * px < 8 || (S3.view === 'walk' && walker.pitch > 1.22); C.addScaledVector(U, below ? -lift : lift);
  if (S3.view !== 'walk') { const y = spot[1] - lift * px, x0 = y < 360 ? 226 : 8, x1 = innerWidth - (y < 360 ? 312 : 8), half = row * px / 2, x = Math.max(x0 + half, Math.min(x1 - half, spot[0])); C.addScaledVector(R, (x - spot[0]) / px); }
  return Array.from({ length: n }, (_, i) => ({ c: C.clone().addScaledVector(R, ((wide + gap) * (i - (n - 1) / 2)) * k), r: R.clone().multiplyScalar(wide * k / 2), u: U.clone().multiplyScalar(high * k / 2) }));
}
/// Where a tile is on the screen now.
export function boxOf(f) { S3.camera.updateMatrixWorld(); const at = v => { const p = v.clone().project(S3.camera); return [(p.x + 1) / 2 * innerWidth, (1 - p.y) / 2 * innerHeight, p.z]; }, c = at(f.c), r = at(f.c.clone().add(f.r)), u = at(f.c.clone().add(f.u)); return { x: c[0], y: c[1], w: 2 * Math.hypot(r[0] - c[0], r[1] - c[1]), h: 2 * Math.hypot(u[0] - c[0], u[1] - c[1]), behind: c[2] > 1 || c[2] < -1 }; }

// ---------- ghosts and marks ----------
const stripes = (() => { const c = document.createElement('canvas'); c.width = c.height = 32; const x = c.getContext('2d'); x.fillStyle = '#fff'; x.fillRect(0, 0, 32, 32); x.strokeStyle = '#7a1208'; x.lineWidth = 9; for (const k of [-32, 0, 32]) { x.beginPath(); x.moveTo(k - 4, 36); x.lineTo(k + 36, -4); x.stroke(); } const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(4, 4); return t; })();
const see = (color, opacity, map) => new THREE.MeshBasicMaterial({ color, map: map ?? null, transparent: true, opacity, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -1 });
const LOOK = { good: see(0x0fa3a3, 0.5), bad: see(0xff6a50, 0.6, stripes), faint: see(0x0fa3a3, 0.22), hover: see(0xffd257, 0.35), sev1: see(0xf2c230, 0.2), sev2: see(0xf08a24, 0.22), sev3: see(0xd42a12, 0.25) };
const line = c => new THREE.LineBasicMaterial({ color: c, depthTest: false }), EDGE = { thin: line(0x8a5a00), hover: line(0xffc21a), bad: line(0xd42a12), good: line(0x067a7a), sev1: new THREE.LineBasicMaterial({ color: 0xc79200 }), sev2: new THREE.LineBasicMaterial({ color: 0xd86a00 }), sev3: new THREE.LineBasicMaterial({ color: 0xd42a12 }) };
const flat = c => new THREE.MeshBasicMaterial({ color: c, side: THREE.DoubleSide, depthTest: false }), TEAL = flat(0x067a7a), GOLD = flat(0xffc21a), RED = flat(0xd42a12);
const FLAG = ['#f2c230', '#f08a24', '#d42a12'].map(c => { const k = document.createElement('canvas'); k.width = k.height = 64; const x = k.getContext('2d'); x.translate(32, 32); x.rotate(Math.PI / 4); x.fillStyle = c; x.strokeStyle = '#1b262e'; x.lineWidth = 4; x.fillRect(-18, -18, 36, 36); x.strokeRect(-18, -18, 36, 36); x.rotate(-Math.PI / 4); x.fillStyle = c === '#d42a12' ? '#fff' : '#1b262e'; x.font = 'bold 34px system-ui'; x.textAlign = 'center'; x.fillText('!', 0, 12); const t = new THREE.CanvasTexture(k); t.colorSpace = THREE.SRGBColorSpace; return new THREE.SpriteMaterial({ map: t, depthTest: false }); });
const cubeEdges = new THREE.EdgesGeometry(cube), cone = new THREE.ConeGeometry(0.11, 0.26, 14), tmp = new Int32Array(N * 4000), some = new Int32Array(N * 4000);
const add = (g, m, order) => { m.renderOrder = order; g.add(m); return m; };
/// Records drawn see-through. ids are looked up in t.
export function ghost(t, ids, look) {
  clear(ghosts); S3.dirty = true; if (!t) return; let n = 0;
  for (const id of ids) {
    const o = HBStore.Find(t, id); if (o < 0 || t[o + 1] === S.K_LEVEL) continue;
    if (t[o + 1] === S.K_OPENING) { const w = HBStore.Find(t, t[o + S.O_WALL]); if (w < 0) continue; const from = n; n = parts(t, w, tmp, n); let keep = from; for (let j = from; j < n; j++) if (tmp[j * N + 2] === id) { tmp.copyWithin(keep * N, j * N, (j + 1) * N); keep++; } n = keep === from || t[o + S.O_TYPE] === S.OP_WINDOW ? T.OpeningOutline(t, o, tmp, keep) : keep; }
    else n = parts(t, o, tmp, n);
    if (t[o + 1] === S.K_FURNITURE) arrow(t, o, look);
  }
  const big = i => [S.K_WALL, S.K_FLOOR].includes(tmp[i * N + G.B_KIND]), pick = (a, b) => { let k = 0; for (let i = 0; i < n; i++) if (big(i) === a) { b.set(tmp.subarray(i * N, i * N + N), k * N); k++; } return k; };
  // walls and floors are faint with sharp edges: a player inside a room being drawn still sees out
  fill(ghosts, some, pick(false, some), () => [LOOK[look], 6], 0.015); const w = pick(true, some); fill(ghosts, some, w, () => [LOOK[look === 'good' ? 'faint' : look], 6], 0.015);
  for (let i = 0; i < w; i++) add(ghosts, new THREE.LineSegments(cubeEdges, look === 'bad' ? EDGE.bad : EDGE.good), 7).applyMatrix4(matrixOf(some, i * N, 0.015));
}
const dart = (() => { const s = new THREE.Shape(); s.moveTo(0.28, 0); s.lineTo(0, 0.2); s.lineTo(0, 0.07); s.lineTo(-0.2, 0.07); s.lineTo(-0.2, -0.07); s.lineTo(0, -0.07); s.lineTo(0, -0.2); return new THREE.ShapeGeometry(s); })();
function arrow(t, o, look) { const r = t[o + S.U_ROT] * Math.PI / 180, d = t[o + S.U_D] / 2 + 330, m = add(ghosts, new THREE.Mesh(dart, look === 'bad' ? RED : TEAL), 9); m.position.copy(v3(t[o + 3] + Math.cos(r) * d, t[o + 4] + Math.sin(r) * d, G.Elevation(t, t[o + 2]) + 25)); m.rotation.set(-Math.PI / 2, 0, r); }
/// list of { id, look: hover|bad|sev1..3, arrow: 'move'|'slide'|'end0'|'end1' }, corner dots { point: [x, y, z], snap } and snapped lines { line: [x0, y0, x1, y1, z] }
export function mark(t, list) {
  clear(marks); S3.dirty = true; if (!t) return;
  for (const k of list) {
    if (k.point) { const d = add(marks, new THREE.Mesh(ball, k.snap ? GOLD : TEAL), 10); d.scale.setScalar(k.snap ? 0.26 : 0.18); d.position.copy(v3(...k.point)); continue; }
    if (k.line) { const [a, b, c, d, z] = k.line; add(marks, new THREE.Line(new THREE.BufferGeometry().setFromPoints([v3(a, b, z), v3(c, d, z)]), k.rush ? EDGE.bad : EDGE.hover), 10); continue; }
    if (k.flag) { const p = topOf(t, k.flag); if (p) { const s = add(marks, new THREE.Sprite(FLAG[Math.max(1, Math.min(3, k.sev)) - 1]), 11); s.scale.setScalar(0.42); s.position.copy(p); } continue; }
    const o = HBStore.Find(t, k.id); if (o < 0) continue; const z = G.Elevation(t, t[o + 2]); let n;
    if (t[o + 1] === S.K_WALL) { tmp.set([G.BAR, S.K_WALL, t[o], t[o + 3], t[o + 4], z, t[o + 5], t[o + 6], z + (S3.view === 'top' ? 1200 : t[o + S.W_HEIGHT]), t[o + S.W_THICK], 0]); n = 1; }
    else if (t[o + 1] === S.K_FLOOR && t[o + S.FL_TYPE] === S.FLOOR_VOID) { const my = (t[o + 4] + t[o + 6]) / 2; tmp.set([G.BAR, S.K_FLOOR, k.id, t[o + 3], my, z - 20, t[o + 5], my, z + 20, t[o + 6] - t[o + 4], 0]); n = 1; }
    else n = t[o + 1] === S.K_OPENING ? T.OpeningOutline(t, o, tmp, 0) : G.RecordBoxes(t, o, tmp, 0);
    const look = k.look ?? 'hover'; if (look !== 'thin') fill(marks, tmp, n, () => [LOOK[look], 5], 0.03);
    if (t[o + 1] !== S.K_STAIR || look === 'thin') for (let i = 0; i < n; i++) add(marks, new THREE.LineSegments(cubeEdges, EDGE[look]), 9).applyMatrix4(matrixOf(tmp, i * N, 0.035));
    if (k.arrow) arrows(t, o, k);
  }
}
/// Just above the middle of a thing.
function topOf(t, id) { const o = HBStore.Find(t, id); if (o < 0) return null; const n = t[o + 1] === S.K_OPENING ? T.OpeningOutline(t, o, tmp, 0) : G.RecordBoxes(t, o, tmp, 0); if (!n) return null; let x = 0, y = 0, z = -1e9; for (let i = 0; i < n * N; i += N) { x += (tmp[i + 3] + tmp[i + 6]) / 2; y += (tmp[i + 4] + tmp[i + 7]) / 2; z = Math.max(z, tmp[i + 5], tmp[i + 8]); } if (S3.view === 'top') z = Math.min(z, G.Elevation(t, t[o + 2]) + 1200); return v3(x / n, y / n, z + 250); }
function arrows(t, o, k) {
  let x, y, dirs; const z = G.Elevation(t, t[o + 2]) + Math.max(60, k.z ?? 60);
  if (t[o + 1] === S.K_OPENING) { const w = HBStore.Find(t, t[o + 3]), l = HBStore.WallLength(t, w), ux = (t[w + 5] - t[w + 3]) / l, uy = (t[w + 6] - t[w + 4]) / l, c = t[o + 4] + t[o + 5] * (k.arrow === 'end0' ? 0 : k.arrow === 'end1' ? 1 : 0.5), g = Math.atan2(uy, ux); x = t[w + 3] + ux * c; y = t[w + 4] + uy * c; dirs = [g, g + Math.PI]; }
  else if (t[o + 1] === S.K_WALL) { const g = Math.atan2(t[o + 6] - t[o + 4], t[o + 5] - t[o + 3]), e = k.arrow === 'end1'; if (k.arrow === 'move') { x = k.x; y = k.y; dirs = [g + Math.PI / 2, g - Math.PI / 2]; } else { x = t[o + (e ? 5 : 3)]; y = t[o + (e ? 6 : 4)]; dirs = [e ? g : g + Math.PI]; } }
  else return;
  for (const g of dirs) { const c = add(marks, new THREE.Mesh(cone, GOLD), 10); c.position.copy(v3(x + Math.cos(g) * 330, y + Math.sin(g) * 330, z)); c.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), new THREE.Vector3(Math.cos(g), 0, -Math.sin(g))); }
}

// ---------- cameras ----------
let zoomR = 12; export const walker = { x: 0, y: -4000, yaw: Math.PI / 2, pitch: -0.15 };
export function size() {
  S3.dirty = true; renderer.setSize(innerWidth, innerHeight); const a = innerWidth / innerHeight; for (const c of [persp, eye]) { c.aspect = a; c.updateProjectionMatrix(); }
  const h = zoomR * 0.56; ortho.left = -h * a; ortho.right = h * a; ortho.top = h; ortho.bottom = -h; ortho.updateProjectionMatrix();
}
addEventListener('resize', size);
export function setView(v) {
  S3.view = v; S3.camera = v === 'top' ? ortho : v === 'walk' ? eye : persp; S3.dirty = true; controls.enabled = v !== 'walk'; if (v === 'walk') return;
  controls.object = S3.camera; controls.enableRotate = v !== 'top'; controls.mouseButtons.RIGHT = v === 'top' ? THREE.MOUSE.PAN : THREE.MOUSE.ROTATE;
  if (v === 'top') { ortho.up.set(0, 0, -1); ortho.position.set(controls.target.x, controls.target.y + 50, controls.target.z); ortho.lookAt(controls.target); } controls.update();
}
export function lookAt(t, level) {
  let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; for (const o of records(t, S.K_WALL)) for (const i of [3, 5]) { x0 = Math.min(x0, t[o + i]); x1 = Math.max(x1, t[o + i]); y0 = Math.min(y0, t[o + i + 1]); y1 = Math.max(y1, t[o + i + 1]); }
  if (x0 > x1) { x0 = 0; y0 = 0; x1 = 12000; y1 = 9000; } const c = v3((x0 + x1) / 2, (y0 + y1) / 2, G.Elevation(t, level)), r = Math.max(8, Math.hypot(x1 - x0, y1 - y0) / 1000);
  c.z += r * 0.06; controls.target.copy(c); persp.position.set(c.x - r * 0.12, c.y + r * 1.1, c.z + r * 0.78); ortho.position.set(c.x, c.y + 50, c.z); zoomR = r; Object.assign(walker, { x: (x0 + x1) / 2, y: y0 - 3500, yaw: Math.PI / 2, pitch: -0.2 }); size(); setView(S3.view);
}
export function zoom(k) { S3.dirty = true; if (S3.view === 'top') { zoomR = Math.min(60, Math.max(2, zoomR * k)); size(); return; } if (S3.view === 'walk') { eye.fov = Math.min(80, Math.max(25, eye.fov * k)); eye.updateProjectionMatrix(); return; } const d = persp.position.clone().sub(controls.target); d.setLength(Math.min(70, Math.max(2, d.length() * k))); persp.position.copy(controls.target).add(d); controls.update(); }
export function raise(dz) { S3.dirty = true; controls.target.y += dz / 1000; persp.position.y += dz / 1000; ortho.position.y += dz / 1000; controls.update(); }
export function pan(right, ahead) { const f = new THREE.Vector3(0, 0, -1); if (S3.view !== 'top') S3.camera.getWorldDirection(f).setY(0).normalize(); const m = new THREE.Vector3(-f.z, 0, f.x).multiplyScalar(right).addScaledVector(f, ahead); controls.target.add(m); S3.camera.position.add(m); controls.update(); S3.dirty = true; }
export function placeEye(z) { eye.position.copy(v3(walker.x, walker.y, z)); eye.rotation.set(walker.pitch, walker.yaw - Math.PI / 2, 0); S3.dirty = true; }

// ---------- pictures for the bar ----------
/// Small pictures of every furniture type, drawn from the real shapes.
export function thumbnails(count, px = 88) {
  const s = new THREE.Scene(); s.add(new THREE.HemisphereLight(0xffffff, 0x8899a0, 2.4)); const l = new THREE.DirectionalLight(0xffffff, 1.8); l.position.set(3, 5, 4); s.add(l);
  const c = new THREE.OrthographicCamera(-1, 1, 1, -1, -20, 40), g = new THREE.Group(), out = []; s.add(g);
  const target = new THREE.WebGLRenderTarget(px, px, { samples: 4 }); target.texture.colorSpace = THREE.SRGBColorSpace; const buf = new Uint8Array(px * px * 4), cv = document.createElement('canvas'); cv.width = cv.height = px; const x = cv.getContext('2d'), alpha = renderer.getClearAlpha();
  for (let k = 0; k < count; k++) {
    const t = HBStore.Create(4, 0, 100), ops = HBEdit.NewBatch(1), back = HBEdit.NewBatch(1), lv = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_LEVEL, 0), w = S.FurnitureSize(k, 0), d = S.FurnitureSize(k, 1), h = S.FurnitureSize(k, 2);
    ops[lv + S.LV_HEIGHT] = 2440; ops[lv + S.LV_DEPTH] = 300; HBEdit.Apply(t, ops, back); const f = HBEdit.NewBatch(1), r = HBEdit.Add(f, HBEdit.OP_PUT, 0, S.K_FURNITURE, t[8]); f.set([0, 0, 270, k, w, d, h], r + 3); HBEdit.Apply(t, f, back);
    clear(g); fill(g, tmp, parts(t, HBStore.At(1), tmp, 0), m => [material(m), m === G.M_GLASS ? 2 : 0]);
    const mid = h / 2000 + P.MountAt(t, HBStore.At(1)) / 1000; c.position.set(4, mid + 3.6, 6); c.lookAt(0, mid, 0); const q = Math.hypot(w, d, h) / 1000 * 0.52; c.left = -q; c.right = q; c.top = q; c.bottom = -q; c.updateProjectionMatrix();
    renderer.setRenderTarget(target); renderer.setClearColor(0, 0); renderer.clear(); renderer.render(s, c); renderer.readRenderTargetPixels(target, 0, 0, px, px, buf);
    const im = x.createImageData(px, px); for (let y = 0; y < px; y++) im.data.set(buf.subarray((px - 1 - y) * px * 4, (px - y) * px * 4), y * px * 4); x.putImageData(im, 0, 0); out.push(cv.toDataURL());
  }
  renderer.setRenderTarget(null); renderer.setClearColor(0, alpha); target.dispose(); clear(g); return out;
}
