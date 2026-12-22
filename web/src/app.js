import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { HBSchema as S, HBStore, HBGrid, HBEdit, HBRules, HBGeom as G, HBFrame, HBFlow as F, HBAdvice as A, HBTools as T, HBPack } from '../kernel.js';
import { readLayout, writeLayout, records, Flow, CAPACITY } from '../layout.js';
import twoStorey from '../../samples/two-storey.json';
import hexagon from '../../samples/hexagon.json';

const $ = id => document.getElementById(id);
const SAMPLES = { 'Two-storey house': twoStorey, 'Hexagon cabin': hexagon };
const words = (k, f) => S.EnumNames(k, f).split(',').map(w => w === 'backdoor' ? 'back door' : w);

// ---------- state ----------
let table, name = '', level = 0, tool = 'look', option = 0, facing = 0, undo = [], redo = [];
const show = { flow: true, xray: false, studs: false };
let drawing = null, ghost = null, drag = null, dirty = true;
const flow = new Flow();

// ---------- scene ----------
const renderer = new THREE.WebGLRenderer({ antialias: true });
renderer.setPixelRatio(Math.min(2, devicePixelRatio)); document.body.prepend(renderer.domElement);
const scene = new THREE.Scene(); scene.background = new THREE.Color(0xdfe8ec);
const persp = new THREE.PerspectiveCamera(45, 1, 0.1, 300), ortho = new THREE.OrthographicCamera(-1, 1, 1, -1, -100, 300);
let camera = persp;
const controls = new OrbitControls(persp, renderer.domElement); controls.maxPolarAngle = Math.PI * 0.49;
controls.mouseButtons = { LEFT: THREE.MOUSE.ROTATE, MIDDLE: THREE.MOUSE.DOLLY, RIGHT: THREE.MOUSE.PAN };
scene.add(new THREE.HemisphereLight(0xffffff, 0x9aa7ad, 2.2)); const sun = new THREE.DirectionalLight(0xffffff, 1.6); sun.position.set(-8, 20, 6); scene.add(sun);
const world = new THREE.Group(); scene.add(world); const overlay = new THREE.Group(); scene.add(overlay);

const M = {}; const mat = (id, color, extra = {}) => { M[id] = new THREE.MeshStandardMaterial({ color, roughness: 0.85, side: THREE.DoubleSide, ...extra }); };
mat(G.M_INTERIOR, 0xf3efe6); mat(G.M_EXTERIOR, 0xd9cdb8); mat(G.M_FLOOR, 0xb9a88f); mat(G.M_STAIR, 0xa98d68);
mat(G.M_GLASS, 0x9fd0e6, { transparent: true, opacity: 0.45 }); mat(G.M_DOOR, 0x9c7a55); mat(G.M_ENTRY, 0xb23a2e); mat(G.M_FURNITURE, 0x8aa0a8);
mat(G.M_CABLE, 0xe0a800, { emissive: 0x6b4f00 }); mat(G.M_DEVICE, 0xffd24a, { emissive: 0x5a4500 }); mat(G.M_LIGHT, 0xfff3b0, { emissive: 0x9a8a30 }); mat(G.M_PANEL, 0x59636b);
mat(G.M_COLD, 0x2b7bd6, { emissive: 0x0b2a55 }); mat(G.M_HOT, 0xd6402b, { emissive: 0x551208 }); mat(G.M_DRAIN, 0x4a4f57); mat(G.M_VENT, 0x8f7bc0);
mat(G.M_STUD, 0xe3c48f); mat(G.M_HEADER, 0xcf9247); mat(G.M_PLATE, 0xd6b076);
const SERVICE = new Set([G.M_CABLE, G.M_DEVICE, G.M_LIGHT, G.M_PANEL, G.M_COLD, G.M_HOT, G.M_DRAIN, G.M_VENT]);
const SHELL = new Set([G.M_INTERIOR, G.M_EXTERIOR, G.M_FLOOR, G.M_DOOR, G.M_ENTRY, G.M_FURNITURE, G.M_STAIR]);
const cube = new THREE.BoxGeometry(1, 1, 1), tube = new THREE.CylinderGeometry(0.5, 0.5, 1, 10); // one unit each, scaled per solid
const v3 = (x, y, z) => new THREE.Vector3(x / 1000, z / 1000, -y / 1000);

function matrixOf(b, p, grow = 0) {
  const a = v3(b[p + 3], b[p + 4], 0), e = v3(b[p + 6], b[p + 7], 0), z0 = b[p + 5] / 1000, z1 = b[p + 8] / 1000, w = (b[p] === G.ROD ? Math.max(28, b[p + 9]) : b[p + 9]) / 1000 + grow;
  const m = new THREE.Matrix4(), q = new THREE.Quaternion();
  if (b[p] === G.BAR) {
    const d = e.clone().sub(a), len = d.length(); q.setFromUnitVectors(new THREE.Vector3(1, 0, 0), len ? d.divideScalar(len) : new THREE.Vector3(1, 0, 0));
    return m.compose(a.add(e).multiplyScalar(0.5).setY((z0 + z1) / 2), q, new THREE.Vector3(len + grow, z1 - z0 + grow, w));
  }
  a.y = z0; e.y = z1; const d = e.clone().sub(a), len = d.length(); q.setFromUnitVectors(new THREE.Vector3(0, 1, 0), d.divideScalar(len || 1));
  return m.compose(a.add(e).multiplyScalar(0.5), q, new THREE.Vector3(w, len + w * 0.8, w));
}

// ---------- drawing the house ----------
const boxes = new Int32Array(G.BSTRIDE * 12000), members = new Int32Array(HBFrame.MSTRIDE * 1000), info = new Int32Array(HBFrame.INFO);
let picks = [];
function visibleLevels() { const z = G.Elevation(table, level); return records(table, S.K_LEVEL).filter(o => table[o + S.LV_ELEV] <= z).map(o => table[o]); }
function build() {
  dirty = true;
  for (const c of [...world.children]) { world.remove(c); c.dispose?.(); }
  picks = []; let n = 0;
  for (const l of visibleLevels()) for (let i = 0; i < table[S.COUNT]; i++) { const o = HBStore.At(i); if (table[o + 2] === l) n = G.RecordBoxes(table, o, boxes, n); }
  if (show.studs) for (const o of records(table, S.K_WALL)) if (visibleLevels().includes(table[o + 2])) n = HBFrame.StudBoxes(table, o, members, HBFrame.FrameWall(table, o, members, info), boxes, n);
  // the plan is cut at 1.2 m, like a drawn one, so doors and windows show
  const top = G.Elevation(table, level) + 1200, cut = camera === ortho && !show.xray;
  const groups = new Map();
  for (let i = 0; i < n; i++) {
    const p = i * G.BSTRIDE, m = boxes[p + G.B_MAT]; if (cut && boxes[p] === G.BAR) { if (boxes[p + 5] >= top) continue; boxes[p + 8] = Math.min(boxes[p + 8], top); }
    if (SERVICE.has(m) && !show.xray && !(tool === 'run')) continue;
    const key = m * 2 + boxes[p]; if (!groups.has(key)) groups.set(key, []); groups.get(key).push(p);
  }
  const see = show.xray || show.studs;
  for (const [key, list] of groups) {
    const m = key >> 1; let material = M[m];
    if (see && SHELL.has(m)) { material = M[m].clone(); material.transparent = true; material.opacity = m === G.M_FLOOR ? 0.35 : 0.13; material.depthWrite = false; }
    const mesh = new THREE.InstancedMesh(key & 1 ? tube : cube, material, list.length); mesh.frustumCulled = false; mesh.renderOrder = see && SHELL.has(m) ? 2 : 0;
    list.forEach((p, i) => mesh.setMatrixAt(i, matrixOf(boxes, p))); mesh.userData.ids = list.map(p => [boxes[p + 1], boxes[p + 2]]); world.add(mesh);
    if (m < G.M_STUD) picks.push(mesh);
  }
}

// ---------- flow ----------
const COLOURS = [null, [0x8d, 0x8d, 0x94], [0x5a, 0x4a, 0x8c], [0x3f, 0x8f, 0xb8], [0x7c, 0xc9, 0x9c], [0xf0, 0x6a, 0x35]];
const KEY = [[5, 'Rushing: hurries past'], [4, 'Lively: good movement'], [3, 'Calm: slow, restful'], [2, 'Dead zone: barely moves'], [1, 'Sealed: no way in']];
$('legend').innerHTML = KEY.map(([c, s]) => `<div class="key"><i style="background:rgb(${COLOURS[c]})"></i>${s}</div>`).join('');
const pixels = new Uint8Array(64 * 64 * 4), tex = new THREE.DataTexture(pixels, 64, 64); tex.magFilter = THREE.LinearFilter; tex.colorSpace = THREE.SRGBColorSpace;
const sheet = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), new THREE.MeshBasicMaterial({ map: tex, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2 })); sheet.rotation.x = -Math.PI / 2; sheet.renderOrder = 1; scene.add(sheet);
const DOTS = 700, dotPos = new Float32Array(DOTS * 3), dotGeo = new THREE.BufferGeometry(); dotGeo.setAttribute('position', new THREE.BufferAttribute(dotPos, 3));
const dots = new THREE.Points(dotGeo, new THREE.PointsMaterial({ color: 0xffffff, size: 0.09, transparent: true, opacity: 0.95, depthWrite: false })); dots.frustumCulled = false; dots.renderOrder = 3; scene.add(dots);
let paths = [], flowReady = false;

function startFlow() { flow.begin(table, level); F.Draft(flow.m, 12); flowReady = false; }
function stepFlow(ms) {
  if (flowReady && flow.settled) return; const stop = performance.now() + ms;
  while (performance.now() < stop) {
    if (flow.step(table, 1500) !== F.DONE) continue;
    showFlow(); flowReady = true; if (flow.settled) return; F.Refine(flow.m, 25);
  }
}
function showFlow() {
  dirty = true;
  const m = flow.m, nx = m[F.NX], ny = m[F.NY], z = G.Elevation(table, level); pixels.fill(0);
  for (let y = 0; y < ny; y++) for (let x = 0; x < nx; x++) {
    const i = y * nx + x, c = flow.cls[i], q = (y * 64 + x) * 4; if (!c) continue;
    // blend between classes by speed so the picture has no steps the solver does not have
    let rgb = COLOURS[c];
    if (c >= 2) { const s = flow.speed[i], at = [0, F.DEAD_BELOW * 1.5, F.LIVELY_ABOVE, F.RUSH_ABOVE * 1.3]; let k = 0; while (k < 2 && s > at[k + 1]) k++; const u = Math.min(1, (s - at[k]) / (at[k + 1] - at[k])); rgb = COLOURS[k + 2].map((v, j) => v + (COLOURS[k + 3][j] - v) * u); }
    pixels[q] = rgb[0]; pixels[q + 1] = rgb[1]; pixels[q + 2] = rgb[2]; pixels[q + 3] = 225;
  }
  tex.needsUpdate = true; const side = 64 * m[F.SIZE] / 1000; sheet.scale.set(side, side, 1); sheet.position.set(m[F.OX] / 1000 + side / 2, z / 1000 + 0.012, -(m[F.OY] / 1000 + side / 2));
  // streamlines to send dots along: from the entry on this level, or from the head of the stairs
  paths = [];
  for (let c = 0; c < m[F.LIVE]; c++) { const i = flow.list[c]; if (flow.fix[i] <= 0) continue; for (const [ax, ay] of [[-0.3, -0.3], [0.3, 0.3], [0.3, -0.3], [-0.3, 0.3], [0, 0]]) { const p = flow.trace(F.CentreX(m, i) + ax * m[F.SIZE], F.CentreY(m, i) + ay * m[F.SIZE], 300); if (p.length > 12) paths.push(p); } }
  readout();
}
function moveDots(now) {
  dots.visible = sheet.visible = show.flow && flowReady && flow.m[F.NX] > 0; if (!dots.visible || !paths.length) { dots.visible = false; return; }
  const z = G.Elevation(table, level) / 1000 + 0.15;
  for (let k = 0; k < DOTS; k++) {
    const p = paths[k % paths.length], n = p.length / 2 - 1, at = ((now / 1000 * 7 + k * 37.7) % n + n) % n, i = Math.floor(at), u = at - i;
    dotPos[k * 3] = (p[i * 2] + (p[i * 2 + 2] - p[i * 2]) * u) / 1000; dotPos[k * 3 + 1] = z; dotPos[k * 3 + 2] = -(p[i * 2 + 1] + (p[i * 2 + 3] - p[i * 2 + 1]) * u) / 1000;
  }
  dotGeo.attributes.position.needsUpdate = true;
}

// ---------- words ----------
function label(o) { const k = table[o + 1]; const f = { [S.K_OPENING]: S.O_TYPE, [S.K_FURNITURE]: S.U_TYPE, [S.K_ELECTRICAL]: S.R_TYPE, [S.K_PLUMBING]: S.R_TYPE }[k]; return f ? words(k, f)[table[o + f]] : S.KindName(k).replace(/s$/, ''); }
function readout() {
  dirty = true;
  const m = flow.m, reached = m[F.REACHED], pc = n => Math.round(100 * n / Math.max(1, reached)), lines = new Int32Array(120), n = A.RushLines(table, level, lines), out = [];
  if (!m[F.NX]) out.push('Lay a floor to see the flow.');
  else if (!m[F.SOURCES]) out.push('Nothing comes in: this level needs an entry door or a stair up to it.');
  else {
    if (!m[F.SINKS]) out.push('Nothing leads out, so nothing moves.');
    out.push(`${pc(m[F.DEAD])} % of the floor is a dead zone.`); if (m[F.RUSH]) out.push(`${pc(m[F.RUSH])} % is rushing.`);
    if (m[F.SEALED]) out.push(`${(m[F.SEALED] * (m[F.SIZE] / 1000) ** 2).toFixed(1)} m² is sealed off.`);
    for (let i = 0; i < n; i++) out.push(`Straight run from the entry to the ${label(HBStore.Find(table, lines[i * 6 + 1]))} #${lines[i * 6 + 1]} (red line).`);
  }
  $('flowText').innerHTML = '<ul>' + out.map(s => `<li>${s}</li>`).join('') + '</ul>';
  for (const c of [...overlay.children]) if (c.userData.rush) overlay.remove(c);
  if (show.flow) for (let i = 0; i < n; i++) { const z = G.Elevation(table, level) + 60, b = new Int32Array([G.ROD, 0, 0, lines[i * 6 + 2], lines[i * 6 + 3], z, lines[i * 6 + 4], lines[i * 6 + 5], z, 50, 0]); const q = new THREE.Mesh(tube, new THREE.MeshBasicMaterial({ color: 0xd4271f })); q.applyMatrix4(matrixOf(b, 0)); q.userData.rush = true; overlay.add(q); }
  const items = records(table, S.K_FURNITURE, level).filter(o => A.Judged(table[o + S.U_TYPE]));
  $('command').innerHTML = items.length ? '<ul>' + items.map(o => { const c = A.Commanding(table, o), f = [1, 2, 4, 8].filter(b => !(c & b)); return `<li>${label(o)} #${table[o]}: ${f.length ? `<span class="poor">${f.map(b => A.CommandText(b, false)).join(', ')}</span>` : '<span class="good">well placed</span>'}</li>`; }).join('') + '</ul>' : '<p class="small">No bed, desk or stove on this level.</p>';
  const list = new Int32Array(400), a = Math.min(200, HBRules.Audit(table, list));
  $('advice').innerHTML = a ? '<ul>' + Array.from({ length: Math.min(a, 8) }, (_, i) => `<li>${list[i * 2 + 1] ? `${label(HBStore.Find(table, list[i * 2 + 1]))} #${list[i * 2 + 1]}: ` : ''}${HBRules.AdviceText(list[i * 2])}</li>`).join('') + '</ul>' + (a > 8 ? `<p class="small">and ${a - 8} more</p>` : '') : '<p class="small">Nothing.</p>';
  $('stats').textContent = `${table[S.COUNT]} objects, ${HBPack.Pack(table).length} bytes to sync or save.`;
}
let sayTimer; function say(s, stay) { $('say').textContent = s; $('say').hidden = !s; clearTimeout(sayTimer); if (!stay) sayTimer = setTimeout(() => say(HINT[tool] ?? '', true), 3500); }

// ---------- edits ----------
function commit(ops, quiet) {
  if (!ops[0]) return HBRules.BAD_EDIT; const back = HBEdit.NewBatch(ops[0]), code = HBEdit.Apply(table, ops, back);
  if (code) { if (!quiet) say('Not placed: ' + HBRules.Text(code) + '.'); return code; }
  undo.push([ops, back]); redo = []; changed(); return 0;
}
function step(from, to, word) {
  const e = from.pop(); if (!e) return say(`Nothing to ${word}.`); const ops = e[1].slice(), back = HBEdit.NewBatch(ops[0]), code = HBEdit.Untouched(table, e[0]) ? HBEdit.Apply(table, ops, back) : HBRules.STALE_UNDO;
  if (code) return say(`Cannot ${word}: ${HBRules.Text(code)}.`); to.push([ops, back]); changed();
}
function changed() { if (HBStore.Find(table, level) < 0) level = 0; fixLevel(); build(); startFlow(); levelsUi(); }
function fixLevel() { if (!level) { const l = records(table, S.K_LEVEL).sort((a, b) => table[a + S.LV_ELEV] - table[b + S.LV_ELEV])[0]; level = l === undefined ? 0 : table[l]; } }
function load(json, title) { const r = readLayout(json); table = r.table; name = r.name || title || ''; level = 0; undo = []; redo = []; drawing = null; setGhost(null); $('grid').value = `${table[S.GRID_KIND]},${table[S.GRID_SIZE]}`; changed(); frame(); }

// ---------- tools ----------
const TOOLS = { look: 'Look around', wall: 'Wall', opening: 'Door or window', furniture: 'Furniture', floor: 'Floor', run: 'Wire or pipe', move: 'Move a wall', remove: 'Remove' };
const HINT = { look: 'Drag to orbit, right-drag to pan, wheel to zoom.', wall: 'Click where the wall starts, then each corner. Esc stops.', opening: 'Point at a wall and click.', furniture: 'Click to place. R turns it.', floor: 'Click two opposite corners. A stair takes one click at its lowest step, R turns it.', run: 'Click points on walls and floors. Esc stops.', move: 'Drag a wall. Rooms and flow follow.', remove: 'Click what should go.' };
const OPTIONS = { wall: ['Interior wall', 'Exterior wall'], opening: words(S.K_OPENING, S.O_TYPE), furniture: words(S.K_FURNITURE, S.U_TYPE), floor: ['Floor', 'Hole in the floor', 'Stair'], run: ['cable', 'cold water', 'hot water', 'drain', 'vent', 'outlet', 'switch', 'light'] };
const SERVICE_BOX = [14, 16, 16, 50, 50];
function setTool(t) { tool = t; option = 0; drawing = null; drag = null; setGhost(null); controls.mouseButtons.LEFT = t === 'look' ? THREE.MOUSE.ROTATE : null; for (const b of $('tools').children) b.setAttribute('aria-pressed', b.dataset.t === t); optionsUi(); say(HINT[t], true); build(); }
function optionsUi() { const l = OPTIONS[tool]; $('options').innerHTML = l ? `<select id="opt" aria-label="Type">${l.map((s, i) => `<option value="${i}">${s[0].toUpperCase() + s.slice(1)}</option>`).join('')}</select>` : ''; if (l) $('opt').onchange = e => { option = +e.target.value; e.target.blur(); }; }
for (const [t, s] of Object.entries(TOOLS)) { const b = document.createElement('button'); b.dataset.t = t; b.textContent = s; b.onclick = () => setTool(t); $('tools').append(b); }
for (const [k, s] of [['flow', 'Flow'], ['xray', 'X-ray: wires and pipes'], ['studs', 'X-ray: studs']]) { const b = document.createElement('button'); b.dataset.s = k; b.textContent = s; b.setAttribute('aria-pressed', show[k]); b.onclick = () => { show[k] = !show[k]; b.setAttribute('aria-pressed', show[k]); build(); readout(); }; $('shows').append(b); }
function levelsUi() {
  $('levels').innerHTML = ''; records(table, S.K_LEVEL).sort((a, b) => table[a + S.LV_ELEV] - table[b + S.LV_ELEV]).forEach((o, i) => { const b = document.createElement('button'), id = table[o]; b.textContent = i + 1; b.setAttribute('aria-label', `Level ${i + 1}`); b.setAttribute('aria-pressed', id === level); b.onclick = () => { level = id; drawing = null; build(); startFlow(); levelsUi(); }; $('levels').append(b); });
  const b = document.createElement('button'); b.textContent = 'Add'; b.onclick = () => { const top = records(table, S.K_LEVEL).sort((a, b) => table[b + S.LV_ELEV] - table[a + S.LV_ELEV])[0], ops = HBEdit.NewBatch(1), r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_LEVEL, 0); ops[r + S.LV_ELEV] = top === undefined ? 0 : table[top + S.LV_ELEV] + table[top + S.LV_HEIGHT] + 300; ops[r + S.LV_HEIGHT] = 2440; ops[r + S.LV_DEPTH] = 300; if (!commit(ops)) { level = ops[2]; changed(); } }; $('levels').append(b);
}

const ray = new THREE.Raycaster(), mouse = new THREE.Vector2(), plane = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0), hitAt = new THREE.Vector3();
function aim(e) { mouse.set(e.clientX / innerWidth * 2 - 1, 1 - e.clientY / innerHeight * 2); ray.setFromCamera(mouse, camera); }
/// Plan position in mm under the pointer, on this level's floor.
function ground() { plane.constant = -G.Elevation(table, level) / 1000; const p = ray.ray.intersectPlane(plane, hitAt); return p ? [p.x * 1000, -p.z * 1000] : null; }
function pick(kinds) { const h = ray.intersectObjects(picks).find(h => { const [k, id] = h.object.userData.ids[h.instanceId]; const o = HBStore.Find(table, id); return o >= 0 && table[o + 2] === level && (!kinds || kinds.includes(k)); }); return h ? { id: h.object.userData.ids[h.instanceId][1], x: h.point.x * 1000, y: -h.point.z * 1000, z: h.point.y * 1000 - G.Elevation(table, level), normal: h.face.normal.clone().transformDirection(new THREE.Matrix4().multiplyMatrices(h.object.matrixWorld, (() => { const m = new THREE.Matrix4(); h.object.getMatrixAt(h.instanceId, m); return m; })())) } : null; }

const GOOD = new THREE.MeshBasicMaterial({ color: 0x0b6e75, transparent: true, opacity: 0.55 }), BAD = new THREE.MeshBasicMaterial({ color: 0xc23b22, transparent: true, opacity: 0.55 });
function setGhost(ops, ok = true, id = 0) {
  dirty = true;
  if (ghost) overlay.remove(ghost); ghost = null; if (!ops) return; ghost = new THREE.Group();
  const b = new Int32Array(G.BSTRIDE * 40), t = table.slice(); let n = 0;
  if (ops[0]) { const back = HBEdit.NewBatch(ops[0]); ops = ops.slice(); const code = HBEdit.Apply(t, ops, back); if (code) { ok = false; for (let i = 0; i < ops[0]; i++) if (ops[HBEdit.OpAt(i)] === HBEdit.OP_PUT) HBStore.Put(t, ops, HBEdit.OpAt(i) + 1); } }
  for (let i = 0; i < ops[0]; i++) { const o = HBStore.Find(t, ops[HBEdit.OpAt(i) + 1]); if (o < 0) continue; if (t[o + 1] === S.K_OPENING) { const w = HBStore.Find(t, t[o + 3]); if (w < 0) continue; const from = n; n = G.RecordBoxes(t, w, b, n); let keep = from; for (let j = from; j < n; j++) if (b[j * G.BSTRIDE + 2] === t[o]) { b.copyWithin(keep * G.BSTRIDE, j * G.BSTRIDE, (j + 1) * G.BSTRIDE); keep++; } n = keep; if (n === from) n = Outline(t, w, o, b, n); } else n = G.RecordBoxes(t, o, b, n); }
  if (id) { const o = HBStore.Find(t, id); if (o >= 0) n = table[o + 1] === S.K_OPENING ? Outline(t, HBStore.Find(t, t[o + 3]), o, b, n) : G.RecordBoxes(t, o, b, n); }
  for (let i = 0; i < n; i++) { const q = new THREE.Mesh(b[i * G.BSTRIDE] ? tube : cube, ok ? GOOD : BAD); q.applyMatrix4(matrixOf(b, i * G.BSTRIDE, 0.02)); q.renderOrder = 5; ghost.add(q); }
  overlay.add(ghost);
}
function Outline(t, w, o, b, n) { const l = HBStore.WallLength(t, w), ux = (t[w + 5] - t[w + 3]) / l, uy = (t[w + 6] - t[w + 4]) / l, a = t[o + 4], e = a + t[o + 5], z = G.Elevation(t, t[o + 2]) + t[o + 7]; b.set([G.BAR, S.K_OPENING, t[o], t[w + 3] + ux * a, t[w + 4] + uy * a, z, t[w + 3] + ux * e, t[w + 4] + uy * e, z + t[o + 6], t[w + S.W_THICK] + 20, 0], n * G.BSTRIDE); return n + 1; }

function plan(e) { // the batch the current tool would commit at the pointer
  const at = ground(), xy = new Int32Array(2), ops = HBEdit.NewBatch(64); if (!level) return null;
  const lv = HBStore.Find(table, level), reach = 250;
  if (tool === 'wall' && at) {
    if (!drawing) { T.SnapPoint(table, level, at[0], at[1], reach, xy); return { point: [xy[0], xy[1]] }; }
    T.SnapWallEnd(table, level, drawing[0], drawing[1], at[0], at[1], reach, xy); if (xy[0] === drawing[0] && xy[1] === drawing[1]) return null;
    HBEdit.AddWall(ops, 0, level, drawing[0], drawing[1], xy[0], xy[1], table[lv + S.LV_HEIGHT], option ? 170 : 115, option); return { ops, point: [xy[0], xy[1]] };
  }
  if (tool === 'opening') {
    const p = pick([S.K_WALL, S.K_OPENING]), s = new Float64Array(1), q = p ? [p.x, p.y] : at; if (!q) return null; const w = T.NearestWall(table, level, q[0], q[1], p ? 400 : 500, s); if (w < 0) return null;
    const width = T.OpeningSize(option, 0), off = T.FitOpening(table, w, s[0], width); if (off < 0) return { no: 'There is no room for it here.' };
    HBEdit.AddOpening(ops, 0, level, table[w], off, width, T.OpeningSize(option, 1), T.OpeningSize(option, 2), option); return { ops };
  }
  if (tool === 'furniture' && at) { HBGrid.Snap(0, 50, at[0], at[1], xy); const r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_FURNITURE, level); ops.set([xy[0], xy[1], facing, option, S.FurnitureSize(option, 0), S.FurnitureSize(option, 1), S.FurnitureSize(option, 2)], r + 3); return { ops }; }
  if (tool === 'floor' && at) { T.SnapPoint(table, level, at[0], at[1], reach, xy); if (option === 2) { T.AddStair(table, ops, level, xy[0], xy[1], facing); return { ops }; } if (!drawing) return { point: [xy[0], xy[1]] }; const r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_FLOOR, level); ops.set([Math.min(drawing[0], xy[0]), Math.min(drawing[1], xy[1]), Math.max(drawing[0], xy[0]), Math.max(drawing[1], xy[1]), option], r + 3); return { ops }; }
  if (tool === 'run') {
    const p = pick([S.K_WALL, S.K_FLOOR, S.K_OPENING]); if (!p && !at) return null; let q = p ? [p.x, p.y, p.z] : [at[0], at[1], 0];
    q = q.map(v => Math.round(v / 50) * 50); if (option > 4) { const type = option - 4; const r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, S.K_ELECTRICAL, level); if (type < 3) q = [Math.round(p?.x ?? q[0]), Math.round(p?.y ?? q[1]), type === 1 ? 400 : 1150]; else q[2] = table[lv + S.LV_HEIGHT] - 30; ops.set([...q, ...q, type, 1], r + 3); return { ops }; }
    if (!drawing) return { point: q }; const kind = option ? S.K_PLUMBING : S.K_ELECTRICAL, r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, kind, level); ops.set([...drawing, ...q, option ? option - 1 : 0, option ? SERVICE_BOX[option] : 1], r + 3); return { ops, point: q };
  }
  return null;
}
/// What Remove would take: the solid under the pointer, or a doorway or floor hole seen at floor height.
function target() {
  const p = pick([S.K_WALL, S.K_OPENING, S.K_FURNITURE, S.K_STAIR, S.K_ELECTRICAL, S.K_PLUMBING, S.K_FLOOR]), g = ground(); if (!g) return p;
  const id = T.EmptyAt(table, level, g[0], g[1]), far = q => q.distanceTo(ray.ray.origin); if (!id) return p;
  return !p || far(v3(p.x, p.y, p.z + G.Elevation(table, level))) > far(hitAt) - 0.05 ? { id } : p;
}
function hover(e) {
  aim(e); if (drag) return dragWall();
  if (tool === 'remove') { const p = target(); setGhost(p ? new Int32Array(1) : null, false, p?.id); return; }
  if (tool === 'move') { const p = pick([S.K_WALL]); setGhost(p ? new Int32Array(1) : null, true, p?.id); return; }
  const p = plan(e); if (p?.ops) setGhost(p.ops); else if (p?.point) { setGhost(new Int32Array(1)); const z = G.Elevation(table, level) + (p.point[2] ?? 0), q = new THREE.Mesh(cube, GOOD); q.position.copy(v3(p.point[0], p.point[1], z + (p.point.length > 2 ? 0 : 1200))); q.scale.set(0.12, p.point.length > 2 ? 0.12 : 2.4, 0.12); ghost.add(q); } else setGhost(null);
}
function click(e) {
  aim(e);
  if (tool === 'remove') { const p = target(); if (!p) return; const ops = HBEdit.NewBatch(60), what = label(HBStore.Find(table, p.id)); if (!HBEdit.AddDelete(ops, table, p.id)) return say('Too much hangs on it.'); if (!commit(ops)) say(`Removed ${what} #${p.id}.`); setGhost(null); return; }
  const p = plan(e); if (!p) return; if (p.no) return say(p.no);
  if (p.ops) { const code = commit(p.ops); if (code) return; if (tool === 'wall') { const done = p.point; drawing = joined(done, p.ops[2]) ? null : done; } else drawing = tool === 'run' ? p.point ?? null : null; }
  else drawing = p.point; hover(e);
}
function joined(pt, self) { return records(table, S.K_WALL, level).some(o => table[o] !== self && ((table[o + 3] === pt[0] && table[o + 4] === pt[1]) || (table[o + 5] === pt[0] && table[o + 6] === pt[1]))); }

function dragWall() {
  const at = ground(); if (!at) return; const w = drag.wall, size = table[S.GRID_SIZE], step = Math.min(size, 500);
  let d = (at[0] - drag.x) * drag.nx + (at[1] - drag.y) * drag.ny; d = Math.round(d / step) * step; if (d === drag.at) return;
  // always from the wall's starting place, so the drag is one undo step
  const t = drag.table.slice(), ops = HBEdit.NewBatch(HBEdit.MAX_OPS), back = HBEdit.NewBatch(HBEdit.MAX_OPS); let code = 0;
  if (d) { if (!T.MoveWall(t, ops, w, Math.round(drag.nx * d), Math.round(drag.ny * d))) return say('Too much hangs on that wall.'); code = HBEdit.Apply(t, ops, back); }
  if (code) return say('Cannot go there: ' + HBRules.Text(code) + '.'); drag.at = d; drag.ops = d ? ops : null; table = t; build(); startFlow(); setGhost(new Int32Array(1), true, w);
}
let down = null; const el = renderer.domElement;
el.addEventListener('pointerdown', e => {
  down = [e.clientX, e.clientY]; if (tool !== 'move' || e.button) return; aim(e); const p = pick([S.K_WALL]), at = ground(); if (!p || !at) return; const o = HBStore.Find(table, p.id), l = HBStore.WallLength(table, o);
  drag = { wall: p.id, x: at[0], y: at[1], nx: -(table[o + 6] - table[o + 4]) / l, ny: (table[o + 5] - table[o + 3]) / l, at: 0, table, ops: null }; el.setPointerCapture(e.pointerId);
});
el.addEventListener('pointermove', e => { if (tool !== 'look') hover(e); });
el.addEventListener('pointerup', e => {
  if (drag) { const d = drag; drag = null; table = d.table; if (d.ops) { const ops = HBEdit.NewBatch(HBEdit.MAX_OPS); T.MoveWall(table, ops, d.wall, Math.round(d.nx * d.at), Math.round(d.ny * d.at)); commit(ops); } else changed(); return; }
  if (e.button || tool === 'look' || !down || Math.hypot(e.clientX - down[0], e.clientY - down[1]) > 5) return; click(e);
});
addEventListener('keydown', e => { if (e.key === 'Escape') { drawing = null; setGhost(null); } if (e.key === 'r' || e.key === 'R') facing = (facing + (table[S.GRID_KIND] ? 30 : 90)) % 360; if (e.key === 'z' && (e.ctrlKey || e.metaKey)) { e.shiftKey ? step(redo, undo, 'redo') : step(undo, redo, 'undo'); e.preventDefault(); } });

// ---------- buttons ----------
$('undo').onclick = () => step(undo, redo, 'undo'); $('redo').onclick = () => step(redo, undo, 'redo');
$('grid').onchange = e => { const [k, s] = e.target.value.split(',').map(Number), ops = HBEdit.NewBatch(1), r = HBEdit.Add(ops, HBEdit.OP_GRID, 0, 0, 0); ops[r + 3] = k; ops[r + 4] = s; commit(ops); drawing = null; };
$('save').onclick = () => { const a = document.createElement('a'); a.href = URL.createObjectURL(new Blob([writeLayout(table, name)], { type: 'application/json' })); a.download = (name || 'house').toLowerCase().replace(/[^a-z0-9]+/g, '-') + '.json'; a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 5000); };
$('open').onclick = () => $('file').click(); $('file').onchange = async e => { const f = e.target.files[0]; if (!f) return; try { load(await f.text(), f.name); say('Opened ' + f.name + '.'); } catch (x) { say('Cannot open it: ' + x.message); } e.target.value = ''; };
const EMPTY = { format: 'vr-house-layout', version: 1, units: 'mm', name: 'New house', grid: { kind: 'square', size: 100 }, levels: [{ id: 1, elevation: 0, height: 2440, floorDepth: 300 }] };
for (const s of [...Object.keys(SAMPLES), 'Empty plot']) $('sample').add(new Option(s, s)); $('sample').onchange = e => { if (e.target.value) load(SAMPLES[e.target.value] ?? EMPTY); e.target.value = ''; };

function frame() {
  let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; for (const o of records(table, S.K_WALL)) for (const i of [3, 5]) { x0 = Math.min(x0, table[o + i]); x1 = Math.max(x1, table[o + i]); y0 = Math.min(y0, table[o + i + 1]); y1 = Math.max(y1, table[o + i + 1]); }
  if (x0 > x1) { x0 = y0 = -5000; x1 = y1 = 5000; } const c = v3((x0 + x1) / 2, (y0 + y1) / 2, G.Elevation(table, level)), r = Math.hypot(x1 - x0, y1 - y0) / 1000;
  controls.target.copy(c); persp.position.set(c.x - r * 0.3, c.y + r * 0.95, c.z + r * 0.85); ortho.position.set(c.x, c.y + 50, c.z); ortho.userData.r = r; size(); controls.update();
}
function view(top) { camera = top ? ortho : persp; controls.object = camera; controls.enableRotate = !top; if (top) { ortho.up.set(0, 0, -1); ortho.position.set(controls.target.x, controls.target.y + 50, controls.target.z); ortho.lookAt(controls.target); } $('vtop').setAttribute('aria-pressed', top); $('v3d').setAttribute('aria-pressed', !top); controls.update(); build(); }
$('v3d').onclick = () => view(false); $('vtop').onclick = () => view(true);
function size() { dirty = true; renderer.setSize(innerWidth, innerHeight); persp.aspect = innerWidth / innerHeight; persp.setViewOffset(innerWidth, innerHeight, 55, 0, innerWidth, innerHeight); const h = (ortho.userData.r ?? 12) * 0.5, a = innerWidth / innerHeight; ortho.left = -h * a; ortho.right = h * a; ortho.top = h; ortho.bottom = -h; ortho.updateProjectionMatrix(); }
addEventListener('resize', size);

load(twoStorey); view(false); setTool('look');
// With "reduce motion" on, nothing drifts across the floor and the page draws only when something changed.
const calm = matchMedia('(prefers-reduced-motion: reduce)');
controls.addEventListener('change', () => { dirty = true; });
renderer.setAnimationLoop(now => {
  if (show.flow) stepFlow(calm.matches ? 14 : 6); controls.update(); if (calm.matches && !dirty) return;
  dirty = false; moveDots(calm.matches ? 0 : now); renderer.render(scene, camera);
});
// for the headless check and the console
window.house = { get table() { return table; }, get level() { return level; }, get settled() { return flowReady && flow.settled; }, flow, json: () => writeLayout(table, name), bytes: () => HBPack.Pack(table), screen: (x, y, z = 0) => { const p = v3(x, y, z + G.Elevation(table, level)).project(camera); return [(p.x + 1) / 2 * innerWidth, (1 - p.y) / 2 * innerHeight]; } };
