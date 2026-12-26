// The open house in 3D: orbit round it, click and move things, or walk through it. See docs/EDITOR.md.
// The pieces are the same solids VRChat shows (HBProps.RecordParts). One unit is one metre: plan x, y, z in mm is (x, z, -y) / 1000.
import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { GTAOPass } from 'three/examples/jsm/postprocessing/GTAOPass.js';
import { OutputPass } from 'three/examples/jsm/postprocessing/OutputPass.js';
import { FullScreenQuad } from 'three/examples/jsm/postprocessing/Pass.js';
import * as K from '../kernel.js';
import { records } from '../layout.js';
import { store, on, emit, select, hover, attempt, run, say, setView, goLevel } from './store.js';
const { HBSchema: S, HBStore, HBGeom: G, HBProps: P, HBPlace, HBRules } = K;
const N = G.BSTRIDE, CUT = 1200, STUB = 90, EYE = 1.62;

// ---------- shapes and materials ----------
function softBox() { // a box with soft edges: a cushion, a mattress
  const g = new THREE.BoxGeometry(1, 1, 1, 6, 6, 6), p = g.attributes.position, v = new THREE.Vector3(), c = new THREE.Vector3(), r = 0.12;
  for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i); c.copy(v).clampScalar(-0.5 + r, 0.5 - r); v.sub(c); if (v.lengthSq()) v.setLength(r); v.add(c); p.setXYZ(i, v.x, v.y, v.z); }
  g.computeVertexNormals(); return g;
}
const SHAPES = []; SHAPES[G.BAR] = new THREE.BoxGeometry(1, 1, 1); SHAPES[G.ROD] = new THREE.CylinderGeometry(0.5, 0.5, 1, 14);
SHAPES[P.OVAL] = new THREE.CylinderGeometry(0.5, 0.5, 1, 32); SHAPES[P.SOFT] = softBox(); SHAPES[P.BALL] = new THREE.SphereGeometry(0.5, 20, 14); SHAPES[P.TAPER] = new THREE.CylinderGeometry(0.32, 0.5, 1, 28);

const M_CAP = 900, M_PLINTH = 901, M_CEILING = 902, M_CLAD = 903; // what only this view draws
const OWN = { [M_CAP]: 0x4b545c, [M_PLINTH]: 0xb3aea4, [M_CEILING]: 0xfbfaf6, [M_CLAD]: null };
const ROUGH = { // material: [roughness, metalness]
  [P.P_STEEL]: [0.32, 0.85], [P.P_CHROME]: [0.12, 0.95], [P.P_BRASS]: [0.28, 0.9], [P.P_TANK]: [0.35, 0.15], [P.P_CERAMIC]: [0.12, 0], [P.P_WATER]: [0.05, 0], [P.P_SCREEN]: [0.15, 0.1], [P.P_BLACK]: [0.35, 0.1],
  [P.P_STONE]: [0.35, 0], [P.P_WOOD]: [0.6, 0], [P.P_WALNUT]: [0.5, 0], [P.P_CABINET]: [0.45, 0], [P.P_WHITE]: [0.4, 0], [P.P_FABRIC]: [0.95, 0], [P.P_CUSHION]: [0.95, 0], [P.P_LINEN]: [0.95, 0], [P.P_BLANKET]: [0.95, 0], [P.P_RUG]: [1, 0], [P.P_RUG2]: [1, 0], [G.M_FLOOR]: [0.55, 0], [G.M_ENTRY]: [0.35, 0],
};
const LINES = new Set([G.M_CABLE, G.M_COLD, G.M_HOT, G.M_DRAIN, G.M_VENT]), SERVICE = new Set([G.M_LIGHT, G.M_PANEL, G.M_DEVICE, P.P_GLOW, P.P_HOT, P.P_COLD]);
// A pattern laid over the colour from the place in the world, so solids of any size carry it at the right scale.
const PATTERN = {
  floor: `if (vUp > 0.5) { float row = floor(vAt.z / 0.14), h = fract(sin(row * 12.9898) * 43758.5453), q = vAt.x / 1.5 + h, n = fract(sin(floor(q) * 78.233 + row * 37.719) * 43758.5453);
      float a = fwidth(vAt.z / 0.14) + 0.02, e = abs(fract(vAt.z / 0.14) - 0.5), b = fwidth(q) + 0.002, f = abs(fract(q) - 0.5);
      diffuseColor.rgb = mix(diffuseColor.rgb, vec3(dot(diffuseColor.rgb, vec3(0.33))), 0.22) * (0.84 + 0.2 * n); diffuseColor.rgb *= 1.0 - 0.3 * min(1.0, 0.05 / a) * smoothstep(0.5 - a, 0.5, e) - 0.3 * min(1.0, 0.01 / b) * smoothstep(0.5 - b, 0.5, f); }
    else diffuseColor.rgb = vec3(0.52, 0.49, 0.44);`,
  clad: `float r = vAt.y / 0.19, w = fwidth(r) + 0.03, f = fract(r); diffuseColor.rgb *= 1.0 - 0.28 * min(1.0, 0.1 / w) * (1.0 - smoothstep(0.0, w, f)) - 0.05 * f;`,
};
function patterned(material, code) {
  material.onBeforeCompile = s => {
    s.vertexShader = 'varying vec3 vAt; varying float vUp;\n' + s.vertexShader.replace('#include <project_vertex>', `#include <project_vertex>
      vec4 at4 = vec4(transformed, 1.0); vec3 up3 = normal;
      #ifdef USE_INSTANCING
        at4 = instanceMatrix * at4; up3 = normalize(mat3(instanceMatrix) * up3);
      #endif
      vAt = (modelMatrix * at4).xyz; vUp = up3.y;`);
    s.fragmentShader = 'varying vec3 vAt; varying float vUp;\n' + s.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\n' + code);
  };
  material.customProgramCacheKey = () => code; return material;
}
const made = new Map();
/// solid: 1 for not see-through at all. clay: everything in one pale colour, so wiring and pipes stand out.
function materialOf(m, solid = 1, clay = false) {
  const key = m + '/' + solid + clay; if (made.has(key)) return made.get(key);
  const colour = OWN[m] ?? P.Colour(m === M_CLAD ? G.M_EXTERIOR : m), [roughness, metalness] = ROUGH[m] ?? [0.85, 0], o = { color: colour, roughness, metalness };
  if (clay) Object.assign(o, { color: new THREE.Color(colour).lerp(new THREE.Color(0xc4ccd1), 0.82), roughness: 0.9, metalness: 0 });
  else if (m < 900 && P.Glows(m)) Object.assign(o, { emissive: colour, emissiveIntensity: LINES.has(m) ? 0.45 : 0.9 });
  if (m === G.M_GLASS) Object.assign(o, { transparent: true, opacity: 0.28, depthWrite: false, roughness: 0.04, metalness: 0.1 });
  if (m === P.P_WATER) Object.assign(o, { transparent: true, opacity: 0.75 });
  if (solid < 1) Object.assign(o, { transparent: true, opacity: solid, depthWrite: false });
  const made1 = new THREE.MeshStandardMaterial(o);
  made.set(key, clay ? made1 : m === G.M_FLOOR ? patterned(made1, PATTERN.floor) : m === M_CLAD ? patterned(made1, PATTERN.clad) : made1); return made.get(key);
}

const A = new THREE.Vector3(), B = new THREE.Vector3(), D = new THREE.Vector3(), Y = new THREE.Vector3(0, 1, 0), Q = new THREE.Quaternion(), M = new THREE.Matrix4(), SC = new THREE.Vector3();
/// Where a solid of HBGeom's format goes.
function matrixOf(b, p) {
  A.set(b[p + 3], 0, -b[p + 4]).divideScalar(1000); B.set(b[p + 6], 0, -b[p + 7]).divideScalar(1000); const z0 = b[p + 5] / 1000, z1 = b[p + 8] / 1000, w = b[p + 9] / 1000;
  if (b[p] === G.ROD) { A.y = z0; B.y = z1; D.subVectors(B, A); const len = D.length(); Q.setFromUnitVectors(Y, len ? D.divideScalar(len) : Y); return M.compose(A.add(B).multiplyScalar(0.5), Q, SC.set(w, len, w)); }
  D.subVectors(B, A); const len = D.length(); Q.setFromAxisAngle(Y, len ? Math.atan2(-D.z, D.x) : 0); A.add(B).multiplyScalar(0.5); A.y = (z0 + z1) / 2;
  return M.compose(A, Q, SC.set(len, z1 - z0, w));
}
/// Solids (rows of N numbers in one array) as instanced meshes, one for each shape and material.
function fill(group, rows, look, order = 0) {
  const sets = new Map();
  for (let p = 0; p < rows.length; p += N) { const key = rows[p + G.B_MAT] * 16 + rows[p]; if (!sets.has(key)) sets.set(key, []); sets.get(key).push(p); }
  for (const [key, list] of sets) {
    const m = key >> 4, mat = look(m), mesh = new THREE.InstancedMesh(SHAPES[key & 15] ?? SHAPES[G.BAR], mat, list.length); list.forEach((p, i) => mesh.setMatrixAt(i, matrixOf(rows, p)));
    mesh.frustumCulled = false; mesh.renderOrder = order + (mat.transparent ? 5 : 0); mesh.castShadow = !mat.transparent && !LINES.has(m) && m !== P.P_SWING; mesh.receiveShadow = !mat.transparent; group.add(mesh);
  }
}
const empty = group => { for (const c of [...group.children]) { group.remove(c); c.dispose?.(); } };
const place = (x, y, z = 0) => new THREE.Vector3(x / 1000, z / 1000, -y / 1000);

// ---------- the solids of a house ----------
const buffer = new Int32Array(N * 6000);
const partsOf = (t, o) => buffer.slice(0, P.RecordParts(t, o, buffer, 0) * N);
/// Wall by wall, because walls are cut or hidden: { id, out: which side is outdoors, rows }. Outer walls get a skin of boards outside and reach down over the floor below them.
function wallsOf(t, level) {
  const zl = G.Elevation(t, level), under = G.LevelBelow(t, level) >= 0, depth = t[HBStore.Find(t, level) + S.LV_DEPTH];
  return records(t, S.K_WALL, level).map(o => {
    const out = t[o + S.W_ROLE] === S.ROLE_EXTERIOR ? P.Outside(t, o) : 0, len = HBStore.WallLength(t, o), ux = (t[o + S.X1] - t[o + S.X0]) / len, uy = (t[o + S.Y1] - t[o + S.Y0]) / len, th = t[o + S.W_THICK], rows = [], body = partsOf(t, o);
    for (let p = 0; p < body.length; p += N) {
      const r = Array.from(body.subarray(p, p + N)); if (!out) { if (t[o + S.W_ROLE] === S.ROLE_INTERIOR) r[8] -= 2; rows.push(...r); continue; } // 2 mm lower: no flicker where it meets an outer wall
      rows.push(...r.with(G.B_MAT, G.M_INTERIOR)); const off = th / 2 + 8, skin = r.slice(), foot = r[5] === zl;
      skin[3] += uy * out * off; skin[4] -= ux * out * off; skin[6] += uy * out * off; skin[7] -= ux * out * off; skin[9] = 16; skin[G.B_MAT] = M_CLAD; if (foot && under) skin[5] -= depth; rows.push(...skin);
    }
    return { id: t[o], o, out, nx: uy * out, ny: -ux * out, rows, openings: [], z: zl };
  });
}
/// Cuts solids at a height above the floor and closes the cut with a dark lid, as a drawn plan does.
function cutAt(rows, z, high, keep = Infinity) {
  const out = [], top = z + high;
  for (let p = 0; p < rows.length; p += N) {
    if (rows[p + 5] >= top) continue; const r = Array.from(rows.slice(p, p + N)); if (r[8] > top && r[0] === G.BAR) { r[8] = top; if (r[1] === S.K_WALL) out.push(...r.with(5, top).with(8, top + 4).with(G.B_MAT, M_CAP)); } else if (r[8] > top + keep) continue;
    out.push(...r);
  }
  return out;
}

export function createView3d(element, { controls: buttons = true } = {}) {
  if (getComputedStyle(element).position === 'static') element.style.position = 'relative';
  const renderer = new THREE.WebGLRenderer({ antialias: false, powerPreference: 'high-performance' }), canvas = renderer.domElement;
  canvas.tabIndex = 0; canvas.setAttribute('aria-label', 'The house in 3D'); Object.assign(canvas.style, { position: 'absolute', inset: '0', width: '100%', height: '100%', display: 'block', outline: 'none', touchAction: 'none' }); element.append(canvas);
  const gl = renderer.getContext(), card = gl.getExtension('WEBGL_debug_renderer_info'), weak = /swiftshader|llvmpipe|software|basic render/i.test(card ? gl.getParameter(card.UNMASKED_RENDERER_WEBGL) : ''); // no graphics card: plainer, but it keeps up
  renderer.setPixelRatio(weak ? 1 : Math.min(2, devicePixelRatio)); renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFShadowMap; renderer.shadowMap.autoUpdate = false; renderer.toneMapping = THREE.NeutralToneMapping; renderer.toneMappingExposure = 1.02;

  const scene = new THREE.Scene(), pmrem = new THREE.PMREMGenerator(renderer); scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture; scene.environmentIntensity = 0.42; pmrem.dispose();
  const orbit = new THREE.PerspectiveCamera(38, 1, 0.3, 400), eye = new THREE.PerspectiveCamera(68, 1, 0.05, 400); eye.rotation.order = 'YXZ';
  const world = new THREE.Group(), walls = new THREE.Group(), moving = new THREE.Group(), group = new THREE.Group(); scene.add(world, walls, moving, group);
  const sky = new THREE.HemisphereLight(0xeaf3ff, 0xb9ad9a, 1.15), sun = new THREE.DirectionalLight(0xfff0db, 2.6); sun.castShadow = true; sun.shadow.mapSize.setScalar(weak ? 1024 : 4096); sun.shadow.normalBias = 0.025; sun.shadow.bias = -0.0002; sun.shadow.radius = 2.4; scene.add(sky, sun, sun.target);

  // ground and sky fade into the colour of the page
  const dome = new THREE.Mesh(new THREE.SphereGeometry(180, 32, 24), new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide, depthWrite: false, toneMapped: false })); dome.renderOrder = -10;
  const lawn = new THREE.Mesh(new THREE.CircleGeometry(1, 96).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ transparent: true, depthWrite: false, toneMapped: false, alphaMap: fade() })); lawn.renderOrder = -9;
  const shade = new THREE.Mesh(new THREE.CircleGeometry(1, 48).rotateX(-Math.PI / 2), new THREE.ShadowMaterial({ opacity: 0.3, depthWrite: false })); shade.receiveShadow = true; shade.renderOrder = -8; scene.add(dome, lawn, shade);
  const metres = new THREE.GridHelper(16, 16, 0x7f8d86, 0x7f8d86); Object.assign(metres.material, { transparent: true, opacity: 0.3, depthWrite: false }); scene.add(metres); // an empty plot, so there is something to see
  function fade() { const c = document.createElement('canvas'); c.width = c.height = 256; const x = c.getContext('2d'), g = x.createRadialGradient(128, 128, 0, 128, 128, 128); g.addColorStop(0, '#fff'); g.addColorStop(0.35, '#ddd'); g.addColorStop(0.7, '#444'); g.addColorStop(1, '#000'); x.fillStyle = g; x.fillRect(0, 0, 256, 256); return new THREE.CanvasTexture(c); }
  /// The colour that comes out as c after the tone mapping, so the horizon is exactly the colour of the page.
  function through(c) { const top = Math.min(0.985, Math.max(c.r, c.g, c.b)); if (top > 0.76) c.multiplyScalar((0.0576 / (1 - top) + 0.52) / top); const low = Math.min(c.r, c.g, c.b); for (const k of 'rgb') c[k] += (low < 0.04 ? Math.sqrt(low / 6.25) - low : 0.04); return c.multiplyScalar(1 / renderer.toneMappingExposure); }
  let themeNow = null;
  function theme() {
    const v = getComputedStyle(element).getPropertyValue('--view-bg').trim(); if (v === themeNow) return; themeNow = v; const c = new THREE.Color(); try { c.setStyle(v || '#e9eef0'); } catch { c.set(0xe9eef0); }
    const hsl = c.getHSL({}), dark = hsl.l < 0.45, high = c.clone().lerp(new THREE.Color(dark ? 0x24303c : 0xa9cbe6), v ? 0.55 : 0.8), p = dome.geometry.attributes.position, col = new Float32Array(p.count * 3), k = new THREE.Color();
    for (let i = 0; i < p.count; i++) { k.copy(c).lerp(high, Math.max(0, Math.min(1, p.getY(i) / 180 * 1.5))); through(k).toArray(col, i * 3); } dome.geometry.setAttribute('color', new THREE.BufferAttribute(col, 3));
    through(lawn.material.color.copy(c).lerp(new THREE.Color(dark ? 0x3a4642 : 0xb9c9ac), dark ? 0.6 : 0.75)); shade.material.opacity = dark ? 0.45 : 0.28; panel.dataset.dark = dark ? 1 : ''; bar?.style.setProperty('--ink', dark ? '#e8edf0' : '#1d2a33'); bar?.style.setProperty('--paper', dark ? 'rgba(26,33,39,.82)' : 'rgba(255,255,255,.86)'); draw();
  }

  // ---------- picture ----------
  let shown = false, dirty = true, asked = 0, mode = 'orbit', W = 0, H = 0, slow = 0, last = 0, wallMode = store.walls3d ?? 'near', glide = null;
  const target = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, samples: weak ? 0 : 4 }), composer = new EffectComposer(renderer, target), pass = new RenderPass(scene, orbit), ao = new GTAOPass(scene, orbit, 4, 4);
  ao.updateGtaoMaterial({ radius: 0.4, distanceExponent: 1.6, thickness: 0.25, scale: 1, samples: 24 }); ao.updatePdMaterial({ lumaPhi: 10, depthPhi: 2, normalPhi: 3, radius: 6, rings: 2, samples: 16 }); ao.blendIntensity = 0.8;
  composer.addPass(pass); composer.addPass(ao); composer.addPass(new OutputPass());
  // selection and hover: drawn as flat shapes into a small picture, whose edge then goes over the big one. Shows through walls.
  const marks = new THREE.Scene(), pickedMat = new THREE.MeshBasicMaterial({ color: 0xff0000, side: THREE.DoubleSide }), hoverMat = new THREE.MeshBasicMaterial({ color: 0x00ff00, side: THREE.DoubleSide }), badMat = new THREE.MeshBasicMaterial({ color: 0x0000ff, side: THREE.DoubleSide }), mask = new THREE.WebGLRenderTarget(4, 4, { samples: weak ? 0 : 4 });
  const edge = new FullScreenQuad(new THREE.ShaderMaterial({ transparent: true, depthTest: false, depthWrite: false, uniforms: { mask: { value: mask.texture }, px: { value: new THREE.Vector2() } }, vertexShader: 'varying vec2 at; void main() { at = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }', fragmentShader: `
    uniform sampler2D mask; uniform vec2 px; varying vec2 at;
    void main() { vec3 near = vec3(0.0), here = texture2D(mask, at).rgb; for (int i = 0; i < 16; i++) { float a = float(i) * 0.3927; near = max(near, texture2D(mask, at + vec2(cos(a), sin(a)) * px * 2.4).rgb); near = max(near, texture2D(mask, at + vec2(cos(a), sin(a)) * px * 1.2).rgb); }
      vec3 line = clamp(near - here, 0.0, 1.0); float bad = max(line.b, here.b * 0.35), sel = max(line.r, here.r * 0.1), hov = line.g * 0.85;
      vec4 c = vec4(1.0, 0.72, 0.16, hov); c = mix(c, vec4(0.05, 0.62, 0.66, sel), step(0.02, sel)); c = mix(c, vec4(0.88, 0.2, 0.12, bad), step(0.02, bad)); gl_FragColor = c; }` }));

  const camera = () => mode === 'walk' ? eye : orbit;
  const draw = () => { dirty = true; if (shown && !asked) asked = requestAnimationFrame(frame); };
  function paint(plain) {
    const c = camera(); if (renderer.shadowMap.needsUpdate) fitSun(); dome.position.copy(c.position); pass.camera = c; ao.camera = c; ao.enabled = !weak && (plain || (slow < 4 && !seeThrough())); composer.render();
    if (plain || !marks.children.length) return; const auto = renderer.autoClear; renderer.setRenderTarget(mask); renderer.setClearColor(0, 0); renderer.clear(); renderer.shadowMap.enabled = false; renderer.render(marks, c); renderer.shadowMap.enabled = true; renderer.setRenderTarget(null); renderer.autoClear = false; edge.render(renderer); renderer.autoClear = auto;
  }
  function frame(now) {
    asked = 0; if (!shown) return; const dt = Math.min(0.1, (now - last) / 1000 || 0.016); last = now; let more = false; if (canvas.clientWidth !== W || canvas.clientHeight !== H) resize(); if (!W || !H) return;
    if (glide) { glide.k = Math.min(1, glide.k + dt / 0.35); const e = 1 - (1 - glide.k) ** 3; ctl.target.lerpVectors(glide.t0, glide.t1, e); orbit.position.lerpVectors(glide.p0, glide.p1, e); if (glide.k === 1) glide = null; more = true; dirty = true; }
    if (mode === 'walk') more = step(dt) || more; else if (ctl.update()) { more = true; dirty = true; if (wallMode === 'near' && nearChanged()) buildWalls(); }
    if (dirty) { dirty = false; paint(); if (more && dt < 0.1) slow = Math.max(0, Math.min(8, slow + (dt > 0.045 ? 1 : -0.5))); } // too slow for soft corners while moving
    else if (slow >= 4) { slow = 0; if (!weak) paint(); }
    if (more || slow >= 4) asked = requestAnimationFrame(frame);
  }
  function resize() { W = canvas.clientWidth; H = canvas.clientHeight; if (!W || !H) return; const r = renderer.getPixelRatio(); renderer.setSize(W, H, false); composer.setPixelRatio(r); composer.setSize(W, H); mask.setSize(W * r, H * r); edge.material.uniforms.px.value.set(1 / W, 1 / H); for (const c of [orbit, eye]) { c.aspect = W / H; c.updateProjectionMatrix(); } dirty = true; }
  const watch = new ResizeObserver(() => { theme(); draw(); }); watch.observe(element);
  const watchTheme = new MutationObserver(theme); for (const e of [document.documentElement, document.body]) watchTheme.observe(e, { attributes: true, attributeFilter: ['class', 'style', 'data-theme'] }); const darkQuery = matchMedia('(prefers-color-scheme: dark)'); darkQuery.addEventListener('change', theme);

  // ---------- the house ----------
  let list = [], picks = [], solids = [], box = new THREE.Box3(), skip = 0, near = '', showing = '';
  const seeThrough = () => (store.layers.wiring || store.layers.pipes) && mode !== 'walk';
  const look = m => !seeThrough() || LINES.has(m) || SERVICE.has(m) ? materialOf(m) : materialOf(m, m === G.M_INTERIOR || m === M_CLAD || m === M_CAP ? 0.2 : m === G.M_FLOOR || m === M_PLINTH ? 0.55 : 1, m !== G.M_GLASS);
  const behind = new Map(), hidden = m => { if (!behind.has(m)) behind.set(m, new THREE.MeshBasicMaterial({ color: P.Colour(m), transparent: true, opacity: 0.4, depthTest: false, depthWrite: false })); return behind.get(m); }; // lines shine faintly through what is before them
  function build() {
    const t = store.table; if (!t || !shown) return; showing = key(); empty(world); sky.intensity = mode === 'walk' ? 1.6 : 1.15; scene.environmentIntensity = mode === 'walk' ? 0.55 : 0.42; picks = []; solids = []; list = []; const z = G.Elevation(t, store.level), walk = mode === 'walk', rows = [], lines = [], layers = store.layers, all = records(t, S.K_LEVEL).map(o => t[o]).filter(l => walk || G.Elevation(t, l) <= z), low = G.LowestLevel(t), under = G.Elevation(t, low) - 160;
    for (const l of all) list.push(...wallsOf(t, l).map(w => ({ ...w, level: l })));
    const by = new Map(list.map(w => [w.id, w]));
    for (let i = 0; i < t[S.COUNT]; i++) {
      const o = HBStore.At(i), id = t[o], kind = t[o + S.KIND], l = t[o + S.LEVEL], open = l === store.level; if (!all.includes(l) || kind === S.K_WALL || kind === S.K_ROOM || kind === S.K_LEVEL || id === skip) continue;
      const line = (kind === S.K_ELECTRICAL && t[o + S.R_TYPE] === S.EL_CABLE) || kind === S.K_PLUMBING;
      if (kind === S.K_FURNITURE && !layers.furniture) continue; if (kind === S.K_PLUMBING && (!layers.pipes || walk || !open)) continue; if (kind === S.K_ELECTRICAL && !(walk ? !line : layers.wiring && open)) continue;
      const parts = partsOf(t, o); if (kind === S.K_OPENING) { const w = by.get(t[o + S.O_WALL]); if (w) w.openings.push({ id, rows: parts }); } else if (line) { parts[9] = Math.max(parts[9], 30); for (const v of parts) lines.push(v); } else for (const v of parts) rows.push(v);
      if (walk) { if (kind === S.K_FLOOR || kind === S.K_STAIR) solids.push(...partsList(G.RecordBoxes(t, o, buffer, 0))); }
      else if (open && kind !== S.K_FLOOR) picks.push(...partsList(kind === S.K_STAIR ? G.RecordBoxes(t, o, buffer, 0) : P.Envelope(t, o, buffer, 0), line ? 30 : 0));
    }
    // a plinth under the lowest outer walls, and in the walk ceilings: below the floor above, with its holes, or as large as the floor
    for (const w of list) if (w.level === low && t[w.o + S.W_ROLE] === S.ROLE_EXTERIOR) rows.push(G.BAR, S.K_WALL, w.id, t[w.o + S.X0], t[w.o + S.Y0], under, t[w.o + S.X1], t[w.o + S.Y1], w.z, t[w.o + S.W_THICK] - 20, M_PLINTH);
    if (walk) for (const l of all) { const o = HBStore.Find(t, l), up = G.LevelAbove(t, l), zc = t[o + S.LV_ELEV] + t[o + S.LV_HEIGHT]; for (const f of records(t, S.K_FLOOR, up >= 0 && records(t, S.K_FLOOR, t[up]).length ? t[up] : l)) { const b = partsOf(t, f); for (let p = 0; p < b.length; p += N) { b[p + 5] = zc - 5; b[p + 8] = zc + (up >= 0 ? -2 : 60); b[p + G.B_MAT] = M_CEILING; } rows.push(...b); } }
    fill(world, rows, look); fill(world, lines, look, 1); fill(world, lines, hidden, 9);
    for (const o of records(t, S.K_FLOOR, store.level)) if (!walk) picks.push(...partsList(P.RecordParts(t, o, buffer, 0)));
    buildWalls(true); bounds(); ghostOf(null); lawn.position.y = under / 1000 - 0.012; shade.position.y = under / 1000 - 0.008; draw();
  }
  function partsList(n, grow = 0) { const out = []; for (let i = 0; i < n; i++) out.push(solidOf(buffer, i * N, grow)); return out; }
  /// A solid for pointing and walking: middle, direction and half sizes in metres.
  function solidOf(b, p, grow) {
    const dx = b[p + 6] - b[p + 3], dy = b[p + 7] - b[p + 4], dz = b[p + 8] - b[p + 5], rod = b[p] === G.ROD, len = Math.hypot(dx, dy), s = { id: b[p + 2], kind: b[p + 1], ux: len > 1 ? dx / len : 1, uy: len > 1 ? dy / len : 0, x: (b[p + 3] + b[p + 6]) / 2, y: (b[p + 4] + b[p + 7]) / 2, z: (b[p + 5] + b[p + 8]) / 2 };
    s.a = len / 2 + grow + (rod ? b[p + 9] / 2 : 0); s.w = b[p + 9] / 2 + grow; s.h = Math.abs(dz) / 2 + grow + (rod ? b[p + 9] / 2 : 0); return s;
  }
  /// In the 'near' mode the outer walls between the camera and the rooms go down to a stub.
  const hides = w => mode !== 'walk' && wallMode === 'near' && w.level === store.level && w.out !== 0 && (orbit.position.x * 1000 - (store.table[w.o + 3] + store.table[w.o + 5]) / 2) * w.nx + (-orbit.position.z * 1000 - (store.table[w.o + 4] + store.table[w.o + 6]) / 2) * w.ny > 0;
  const nearNow = () => list.filter(hides).map(w => w.id).join();
  const nearChanged = () => nearNow() !== near;
  function rowsOf(w) {
    const down = hides(w), high = mode === 'walk' || w.level !== store.level || wallMode === 'full' ? 0 : wallMode === 'cut' ? CUT : down ? STUB : w.out ? 0 : 0, all = [w.rows, ...(down ? [] : w.openings.map(o => o.rows))];
    return all.map((r, i) => high ? cutAt(r, w.z, high, i ? 200 : 0) : r);
  }
  function buildWalls() {
    empty(walls); near = nearNow(); const rows = []; for (const w of list) for (const r of rowsOf(w)) for (const v of r) rows.push(v); fill(walls, rows, look);
    picks = picks.filter(p => p.kind !== S.K_WALL && p.kind !== S.K_OPENING); if (mode === 'walk') { solids = solids.filter(p => p.kind !== S.K_WALL); }
    for (const w of list) {
      if (mode === 'walk') { for (let p = 0; p < w.rows.length; p += N) if (w.rows[p + 9] !== 16) solids.push(solidOf(w.rows, p, 0)); continue; } if (w.level !== store.level) continue;
      const [own] = rowsOf(w); for (let p = 0; p < own.length; p += N) picks.push(solidOf(own, p, own[p + 8] - w.z <= STUB + 4 ? 40 : 0));
      if (!hides(w)) for (const q of w.openings) { P.Envelope(store.table, HBStore.Find(store.table, q.id), buffer, 0); if (wallMode === 'cut') { if (buffer[5] >= w.z + CUT) continue; buffer[8] = Math.min(buffer[8], w.z + CUT); } picks.push(solidOf(buffer, 0, 12)); }
    }
    renderer.shadowMap.needsUpdate = true; mark(); draw();
  }
  function bounds() {
    box.makeEmpty(); const t = store.table; for (const w of list) { box.expandByPoint(place(t[w.o + 3], t[w.o + 4], w.z)); box.expandByPoint(place(t[w.o + 5], t[w.o + 6], w.z + t[w.o + S.W_HEIGHT])); }
    for (const s of picks.concat(solids)) if (s.kind === S.K_FLOOR || s.kind === S.K_FURNITURE) { box.expandByPoint(place(s.x - s.a, s.y - s.a, s.z)); box.expandByPoint(place(s.x + s.a, s.y + s.a, s.z)); }
    if (box.isEmpty()) box.set(new THREE.Vector3(-3, 0, -3), new THREE.Vector3(3, 2.5, 3)); metres.visible = !list.length; const c = box.getCenter(new THREE.Vector3()), r = box.getSize(new THREE.Vector3()).length() / 2;
    for (const m of [lawn, shade]) { m.position.x = c.x; m.position.z = c.z; m.scale.setScalar(Math.max(18, r * 3.4)); }
  }
  /// Late morning: the sun stands a little east of the real south, 48 degrees up. Its shadow map covers the house and no more.
  function fitSun() {
    const c = box.getCenter(new THREE.Vector3()), r = box.getSize(new THREE.Vector3()).length() / 2 + 1.5, a = (90 + store.table[S.NORTH] + 205) * Math.PI / 180, up = 48 * Math.PI / 180; sun.target.position.copy(c); sun.target.updateMatrixWorld();
    sun.position.set(c.x + Math.cos(a) * Math.cos(up) * (r + 20), c.y + Math.sin(up) * (r + 20), c.z - Math.sin(a) * Math.cos(up) * (r + 20)); const s = sun.shadow.camera; s.left = s.bottom = -r; s.right = s.top = r; s.near = 1; s.far = 2 * r + 40; s.updateProjectionMatrix();
  }

  // ---------- selection ----------
  function rowsFor(id) {
    const t = store.table, o = HBStore.Find(t, id); if (o < 0 || t[o + S.LEVEL] !== store.level) return []; const kind = t[o + 1];
    if (kind === S.K_WALL) { const w = list.find(w => w.id === id); return w ? rowsOf(w)[0] : []; }
    if (kind === S.K_OPENING) { const w = list.find(w => w.id === t[o + S.O_WALL]), i = w ? w.openings.findIndex(q => q.id === id) : -1; if (i < 0 || hides(w)) return []; const r = rowsOf(w)[i + 1]; if (r?.length) return r; P.Envelope(t, o, buffer, 0); return cutAt(buffer.slice(0, N), w.z, wallMode === 'cut' ? CUT : 1e5); }
    return kind === S.K_ROOM ? [] : partsOf(t, o);
  }
  function mark() {
    empty(marks); if (mode === 'walk' || !store.table) return; if (skip) { fill(marks, movingRows, () => movingBad ? badMat : pickedMat); return; }
    for (const id of store.sel) fill(marks, rowsFor(id), () => pickedMat); if (store.hover && !store.sel.has(store.hover)) fill(marks, rowsFor(store.hover), () => hoverMat);
  }
  let movingRows = [], movingBad = false;
  /// The piece in the hand, out of the house it would be in. null puts it back.
  function ghostOf(t, id, bad) { empty(moving); movingRows = []; if (!t) return; movingBad = bad; movingRows = partsOf(t, HBStore.Find(t, id)); fill(moving, movingRows, look); renderer.shadowMap.needsUpdate = true; mark(); draw(); }

  // ---------- pointing ----------
  const ray = new THREE.Raycaster(), at2 = new THREE.Vector2();
  function aim(e) { const r = canvas.getBoundingClientRect(); at2.set((e.clientX - r.left) / r.width * 2 - 1, 1 - (e.clientY - r.top) / r.height * 2); ray.setFromCamera(at2, camera()); const o = ray.ray.origin, d = ray.ray.direction; return { x: o.x * 1000, y: -o.z * 1000, z: o.y * 1000, dx: d.x, dy: -d.z, dz: d.y }; }
  /// Distance in mm along the ray to a solid, or Infinity.
  function meet(r, s) {
    let near = 0, far = Infinity; const px = r.x - s.x, py = r.y - s.y;
    for (const [p, d, h] of [[px * s.ux + py * s.uy, r.dx * s.ux + r.dy * s.uy, s.a], [-px * s.uy + py * s.ux, -r.dx * s.uy + r.dy * s.ux, s.w], [r.z - s.z, r.dz, s.h]]) {
      if (Math.abs(d) < 1e-9) { if (Math.abs(p) > h) return Infinity; continue; } let a = (-h - p) / d, b = (h - p) / d; if (a > b) [a, b] = [b, a]; near = Math.max(near, a); far = Math.min(far, b); if (near > far) return Infinity;
    }
    return near;
  }
  /// The first thing under the pointer: { id, kind, at: [x, y] } with id 0 for a floor or the ground; null for the sky.
  function pick(e) {
    const r = aim(e), through = seeThrough(); let best = Infinity, hit = null;
    for (const s of picks) { if (through && (s.kind === S.K_WALL || s.kind === S.K_FLOOR)) continue; const d = meet(r, s) - (s.kind === S.K_ELECTRICAL || s.kind === S.K_PLUMBING ? 60 : 0); if (d < best) { best = d; hit = s; } }
    if (!hit && through) for (const s of picks) { const d = meet(r, s); if (d < best) { best = d; hit = s; } }
    if (hit) return { id: hit.kind === S.K_FLOOR ? 0 : hit.id, kind: hit.kind, at: [Math.round(r.x + r.dx * best), Math.round(r.y + r.dy * best)], z: r.z + r.dz * best };
    const z = G.Elevation(store.table, store.level), d = (z - r.z) / r.dz; return r.dz < 0 ? { id: 0, kind: 0, at: [Math.round(r.x + r.dx * d), Math.round(r.y + r.dy * d)], z } : null;
  }
  let press = null, drag = null, hovering = 0;
  canvas.addEventListener('pointerdown', e => {
    canvas.focus({ preventScroll: true }); if (mode === 'walk') { looking = [e.clientX, e.clientY]; canvas.setPointerCapture(e.pointerId); return; } glide = null; press = { x: e.clientX, y: e.clientY, button: e.button, moved: false, hit: pick(e) };
    const id = press.hit?.id, o = id ? HBStore.Find(store.table, id) : -1; if (e.button === 0 && o >= 0 && store.sel.has(id) && store.table[o + 1] === S.K_FURNITURE && store.tool.name === 'select') { ctl.enabled = false; canvas.setPointerCapture(e.pointerId); drag = { id, z: press.hit.z, at: press.hit.at, x: store.table[o + 3], y: store.table[o + 4], turn: store.table[o + S.U_ROT] }; }
  }, true);
  canvas.addEventListener('pointermove', e => {
    if (mode === 'walk') { if (document.pointerLockElement === canvas) turn(e.movementX, e.movementY); else if (looking) { turn(e.clientX - looking[0], e.clientY - looking[1]); looking = [e.clientX, e.clientY]; } return; }
    if (press && Math.hypot(e.clientX - press.x, e.clientY - press.y) > 4) press.moved = true;
    if (drag && press?.moved) { dragTo(e); return; } if (press || e.pointerType === 'touch') return; if (!hovering) hovering = requestAnimationFrame(() => { hovering = 0; if (press || !shown || mode === 'walk') return; const h = pick(e); hover(h?.id ?? 0); canvas.style.cursor = h?.id && store.sel.has(h.id) && h.kind === S.K_FURNITURE ? 'grab' : h?.id ? 'pointer' : ''; });
  });
  function dragTo(e) {
    const r = aim(e), d = (drag.z - r.z) / r.dz; if (!(d > 0)) return; const x = Math.round(drag.x + r.x + r.dx * d - drag.at[0]), y = Math.round(drag.y + r.y + r.dy * d - drag.at[1]); drag.to = [x, y]; if (!skip) { skip = drag.id; build(); } canvas.style.cursor = 'grabbing';
    const p = attempt((t, ops) => HBPlace.FurnitureMove(t, ops, drag.id, x, y, -(100 + drag.turn))), bad = p.code && p.code !== HBRules.NOTHING; let t = p.table;
    if (bad) { t = store.table.slice(); const o = HBStore.Find(t, drag.id); t[o + 3] = x; t[o + 4] = y; } ghostOf(t, drag.id, bad);
  }
  function drop(commit) {
    const d = drag; drag = null; ctl.enabled = true; canvas.style.cursor = ''; if (!skip) return false; skip = 0; ghostOf(null);
    if (!(commit && d.to && run('Furniture moved', (t, ops) => HBPlace.FurnitureMove(t, ops, d.id, ...d.to, -(100 + d.turn)))?.length)) build(); return true;
  }
  canvas.addEventListener('pointerup', e => {
    if (mode === 'walk') { looking = null; return; } const p = press; press = null; if (drop(true) || !p || p.moved || p.button === 1) return; if (store.tool.name !== 'select' && p.button === 0) return void say('Place things on the plan. Here you can look, select and move furniture.');
    const id = p.hit?.id ?? 0, more = e.shiftKey || e.ctrlKey || e.metaKey; if (!(p.button === 2 && store.sel.has(id))) select(id ? [id] : [], more); if (p.hit && !more) emit('menu', { x: e.clientX, y: e.clientY, id, at: p.hit.at });
  });
  canvas.addEventListener('pointercancel', () => { press = null; looking = null; drop(false); }); canvas.addEventListener('pointerleave', () => { if (!press) hover(0); }); canvas.addEventListener('contextmenu', e => e.preventDefault());

  const ctl = new OrbitControls(orbit, canvas); ctl.enableDamping = true; ctl.dampingFactor = 0.14; ctl.maxPolarAngle = Math.PI * 0.497; ctl.minDistance = 1.2; ctl.maxDistance = 90; ctl.zoomToCursor = true; ctl.screenSpacePanning = false; ctl.addEventListener('change', draw); ctl.addEventListener('start', draw);
  /// The whole house in the picture, from the front left, or from where the camera looks now.
  function fit(keep = false) {
    if (!W || !H) resize(); const c = box.getCenter(new THREE.Vector3()), size = box.getSize(new THREE.Vector3()), dir = keep ? orbit.position.clone().sub(ctl.target).normalize() : new THREE.Vector3(-0.42, 0.95, 0.78).normalize(); c.y = box.min.y + size.y * 0.35;
    const h = Math.tan(orbit.fov * Math.PI / 360), w = h * orbit.aspect, right = new THREE.Vector3().crossVectors(Y, dir).normalize(), up = new THREE.Vector3().crossVectors(dir, right); let far = 3; const q = new THREE.Vector3();
    for (let i = 0; i < 8; i++) { q.set(i & 1 ? box.max.x : box.min.x, i & 2 ? box.max.y : box.min.y, i & 4 ? box.max.z : box.min.z).sub(c); far = Math.max(far, q.dot(dir) + Math.max(Math.abs(q.dot(right)) / w, Math.abs(q.dot(up)) / h) * 1.06); }
    const to = c.clone().addScaledVector(dir, far); if (!shown || first || matchMedia('(prefers-reduced-motion: reduce)').matches) { ctl.target.copy(c); orbit.position.copy(to); ctl.update(); if (wallMode === 'near') buildWalls(); } else glide = { k: 0, t0: ctl.target.clone(), t1: c, p0: orbit.position.clone(), p1: to }; draw();
  }
  let first = true;

  // ---------- the walk ----------
  const feet = new THREE.Vector3(), keys = new Set(); let looking = null, yaw = 0, pitch = 0;
  function turn(dx, dy) { yaw -= dx * 0.0032; pitch = Math.max(-1.45, Math.min(1.45, pitch - dy * 0.0032)); draw(); }
  const covers = (s, x, y, r) => { const px = x - s.x, py = y - s.y; return Math.abs(px * s.ux + py * s.uy) < s.a + r && Math.abs(-px * s.uy + py * s.ux) < s.w + r; };
  /// A wall at the height of the body. Doors are open to whoever walks.
  const blocked = (x, y, z) => solids.some(s => s.kind === S.K_WALL && s.z + s.h > z + 450 && s.z - s.h < z + 1500 && covers(s, x, y, 180));
  /// The highest floor or step not more than half a metre above the feet.
  const footing = (x, y, z) => { let top = null; for (const s of solids) if (s.kind !== S.K_WALL && s.z + s.h <= z + 500 && covers(s, x, y, 20)) top = Math.max(top ?? -1e9, s.z + s.h); return top ?? G.Elevation(store.table, G.LowestLevel(store.table)) - 160; };
  function step(dt) {
    const go = (keys.has('KeyW') || keys.has('ArrowUp') ? 1 : 0) - (keys.has('KeyS') || keys.has('ArrowDown') ? 1 : 0), side = (keys.has('KeyD') ? 1 : 0) - (keys.has('KeyA') ? 1 : 0), spin = (keys.has('ArrowLeft') ? 1 : 0) - (keys.has('ArrowRight') ? 1 : 0); let moving = false;
    if (spin) { yaw += spin * dt * 1.8; moving = true; }
    if (go || side) { const v = (keys.has('ShiftLeft') ? 4.2 : 2.1) * dt * 1000 / Math.hypot(go, side), c = Math.cos(yaw), s = Math.sin(yaw), dx = (-s * go + c * side) * v, dy = (c * go + s * side) * v, stuck = blocked(feet.x, feet.y, feet.z); if (stuck || !blocked(feet.x + dx, feet.y, feet.z)) feet.x += dx; if (stuck || !blocked(feet.x, feet.y + dy, feet.z)) feet.y += dy; moving = true; }
    const z = footing(feet.x, feet.y, feet.z), dz = z - feet.z; if (Math.abs(dz) > 1) { feet.z += dz > 0 ? Math.min(dz, dt * 2600) : Math.max(dz, -dt * 4500); moving = true; }
    eye.position.copy(place(feet.x, feet.y, feet.z)).y += EYE; eye.rotation.set(pitch, yaw, 0); if (moving) dirty = true;
    const here = records(store.table, S.K_LEVEL).filter(o => store.table[o + S.LV_ELEV] <= feet.z + 300).sort((a, b) => store.table[b + S.LV_ELEV] - store.table[a + S.LV_ELEV])[0]; if (here !== undefined && Math.abs(dz) < 50 && store.table[here] !== store.level) goLevel(store.table[here]);
    return moving;
  }
  /// Just inside the front door, looking in; else in the middle of the open level.
  function enter() {
    const t = store.table, door = records(t, S.K_OPENING, store.level).filter(o => t[o + S.O_TYPE] === S.OP_ENTRY)[0] ?? -1, c = box.getCenter(new THREE.Vector3()); feet.set(c.x * 1000, -c.z * 1000, G.Elevation(t, store.level)); yaw = 0; pitch = -0.06;
    if (door >= 0) { const w = HBStore.Find(t, t[door + S.O_WALL]), len = HBStore.WallLength(t, w), ux = (t[w + 5] - t[w + 3]) / len, uy = (t[w + 6] - t[w + 4]) / len, a = t[door + S.O_OFFSET] + t[door + S.O_WIDTH] / 2, out = P.Outside(t, w) || 1, nx = -uy * out, ny = ux * out; feet.x = t[w + 3] + ux * a + nx * 700; feet.y = t[w + 4] + uy * a + ny * 700; yaw = Math.atan2(-nx, ny); }
  }
  canvas.addEventListener('keydown', e => {
    if (mode !== 'walk') { if (e.code === 'Escape' && drag) { drop(false); e.stopPropagation(); } return; } if (e.ctrlKey || e.metaKey || e.altKey) return; if (e.code === 'Escape') { e.stopPropagation(); setMode('orbit'); return; }
    if (/^(Key[WASD]|Arrow.*|ShiftLeft)$/.test(e.code)) { keys.add(e.code); e.preventDefault(); e.stopPropagation(); last = performance.now(); draw(); }
  });
  canvas.addEventListener('keyup', e => { keys.delete(e.code); }); canvas.addEventListener('blur', () => { keys.clear(); looking = null; });
  function setMode(m) {
    if (m === mode || (m !== 'walk' && m !== 'orbit')) return; mode = m; keys.clear(); looking = null; press = null; ctl.enabled = m === 'orbit'; hover(0); if (m === 'walk') enter(); else if (document.pointerLockElement === canvas) document.exitPointerLock();
    build(); if (m === 'walk') { canvas.focus({ preventScroll: true }); canvas.style.cursor = ''; } else fit(true); buttonsNow(); setView({ view3d: m });
  }

  // ---------- the buttons in the picture ----------
  const panel = document.createElement('div'); let bar = null;
  if (buttons) {
    panel.innerHTML = `<style>.v3bar{--ink:#1d2a33;--paper:rgba(255,255,255,.86);position:absolute;left:12px;bottom:12px;display:flex;flex-wrap:wrap;gap:8px;align-items:center;font:500 13px/1 system-ui,sans-serif;color:var(--ink)}.v3bar>div{display:flex;background:var(--paper);border-radius:9px;padding:3px;box-shadow:0 1px 5px rgba(0,0,0,.18);backdrop-filter:blur(8px)}.v3bar button{all:unset;box-sizing:border-box;cursor:pointer;padding:8px 11px;border-radius:7px;min-height:32px}.v3bar button:hover{background:color-mix(in srgb,var(--ink) 9%,transparent)}.v3bar button[aria-pressed=true]{background:#0b7f86;color:#fff}.v3bar button:focus-visible{outline:2px solid #0b9aa3}.v3bar p{margin:0;padding:8px 11px}</style>
      <div class="v3bar"><div role="group" aria-label="Walls"><button data-w="near" title="Hide the outer walls that stand in the way">Open</button><button data-w="cut" title="Cut all walls at 1.2 m">Cut</button><button data-w="full" title="Show all walls">Walls</button></div><div><button data-a="fit" title="Show the whole house">Fit</button><button data-a="walk">Walk through</button></div><div class="v3hint" hidden><p>W A S D to walk, drag to look round, Esc to leave</p></div></div>`;
    bar = panel.querySelector('.v3bar'); element.append(panel); bar.addEventListener('click', e => { const b = e.target.closest('button'); if (!b) return; if (b.dataset.w) setWalls(b.dataset.w); else if (b.dataset.a === 'fit') mode === 'walk' ? setMode('orbit') : fit(); else setMode(mode === 'walk' ? 'orbit' : 'walk'); });
  }
  function buttonsNow() { if (!bar) return; for (const b of bar.querySelectorAll('[data-w]')) b.setAttribute('aria-pressed', b.dataset.w === wallMode); bar.querySelector('[data-w]').parentElement.hidden = mode === 'walk'; bar.querySelector('[data-w]').parentElement.style.display = mode === 'walk' ? 'none' : ''; const w = bar.querySelector('[data-a=walk]'); w.textContent = mode === 'walk' ? 'Stop walking' : 'Walk through'; bar.querySelector('.v3hint').hidden = mode !== 'walk'; bar.querySelector('.v3hint').style.display = mode === 'walk' ? '' : 'none'; }
  function setWalls(m) { if (!['near', 'cut', 'full'].includes(m)) return; wallMode = m; store.walls3d = m; buildWalls(); buttonsNow(); }

  // ---------- wiring up ----------
  const key = () => [store.version, mode === 'walk' ? '' : store.level, mode, store.layers.furniture, store.layers.wiring, store.layers.pipes].join();
  const refresh = () => { if (shown && store.table && key() !== showing) build(); };
  const off = [on('doc', () => { if (drag) drop(false); refresh(); }), on('view', refresh), on('sel', () => { if (shown) { mark(); draw(); } }), on('open', () => { if (!shown) { first = true; return; } if (mode === 'walk') setMode('orbit'); build(); fit(); })];
  buttonsNow(); theme();
  return {
    show(yes) { shown = !!yes; if (!shown) { keys.clear(); if (asked) cancelAnimationFrame(asked); asked = 0; return; } theme(); resize(); if (!store.table) return; showing = ''; refresh(); if (first) { fit(); first = false; } draw(); },
    mode: setMode, walls: setWalls, fit: () => mode === 'walk' ? setMode('orbit') : fit(), draw, group, place, camera,
    /// A PNG as data URL, without outlines.
    snapshot() { const was = shown; if (!was) { shown = true; resize(); showing = ''; refresh(); if (first) { fit(); first = false; } } if (!W || !H) { shown = was; return ''; } paint(true); const url = canvas.toDataURL('image/png'); shown = was; draw(); return url; },
    destroy() { shown = false; off.forEach(f => f()); if (asked) cancelAnimationFrame(asked); watch.disconnect(); watchTheme.disconnect(); darkQuery.removeEventListener('change', theme); ctl.dispose(); for (const g of [world, walls, moving, marks]) empty(g); composer.dispose(); target.dispose(); mask.dispose(); renderer.dispose(); canvas.remove(); panel.remove(); },
  };
}
