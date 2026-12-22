// The feng shui part of the page: qi on the floor (our drawing), marks on what a rule is about, and the list (tradition).
import * as THREE from 'three';
import * as K from '../kernel.js';
import { Flow } from '../layout.js';
import { scene, S3 } from './scene.js';
const { HBGeom: G, HBFlow: F, HBAdvice: A } = K;
export const flow = new Flow(); export const state = { on: true, ready: false };
const css = c => `rgb(${c.join()})`, GREY = [150, 150, 154], VIOLET = [138, 106, 176], PALE = [168, 206, 226], DEEP = [38, 92, 158], GREEN = [120, 196, 140], ORANGE = [240, 106, 53];
export const KEY = [[css(ORANGE), 'Rushing: straight and fast'], [css(GREEN), 'On its way from room to room'], [`linear-gradient(90deg,${css(PALE)},${css(DEEP)})`, 'Gathering: calm, deeper = quieter'], [css(VIOLET), 'Shut off by furniture'], [css(GREY), 'No way in']];
const pixels = new Uint8Array(64 * 64 * 4), tex = new THREE.DataTexture(pixels, 64, 64); tex.magFilter = THREE.LinearFilter; tex.colorSpace = THREE.SRGBColorSpace;
const sheet = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), new THREE.MeshBasicMaterial({ map: tex, transparent: true, opacity: 0.8, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2 })); sheet.rotation.x = -Math.PI / 2; sheet.renderOrder = 1; sheet.visible = false; scene.add(sheet);
const DOTS = 500, dotPos = new Float32Array(DOTS * 3), dotGeo = new THREE.BufferGeometry(); dotGeo.setAttribute('position', new THREE.BufferAttribute(dotPos, 3));
const dots = new THREE.Points(dotGeo, new THREE.PointsMaterial({ color: 0xffffff, size: 0.06, transparent: true, opacity: 0.95, depthWrite: false })); dots.frustumCulled = false; dots.renderOrder = 3; scene.add(dots);
let paths = [], table, level, raw = [];
export function start(t, l) { table = t; level = l; state.ready = false; raw = []; if (l) flow.begin(t, l); }
/// Works for up to ms milliseconds. True when there is a new picture.
export function work(ms) { if (!level || state.ready) return false; const stop = performance.now() + ms; while (performance.now() < stop) if (flow.step(table, 1500) === F.DONE) { raw = flow.advise(table); paint(); return state.ready = true; } return false; }
const measure = (p, fast) => { const d = [0]; for (let i = 2; i < p.length; i += 2) d.push(d.at(-1) + Math.hypot(p[i] - p[i - 2], p[i + 1] - p[i - 1])); return { p, d, len: d.at(-1), v: fast ? 3400 : 1100 }; };
function paint() {
  S3.dirty = true; const m = flow.m, nx = m[F.NX], ny = m[F.NY], z = G.Elevation(table, level), mix = (a, b, u) => a.map((v, i) => v + (b[i] - v) * u); pixels.fill(0);
  for (let y = 0; y < ny; y++) for (let x = 0; x < nx; x++) { const i = y * nx + x, c = flow.cls[i]; if (c) pixels.set([...[, GREY, VIOLET, mix(DEEP, PALE, Math.max(0, Math.min(1, (flow.speed[i] - 0.2) / 0.7))), GREEN, ORANGE][c], 230], (y * 64 + x) * 4); }
  tex.needsUpdate = true; const side = 64 * m[F.SIZE] / 1000; sheet.scale.set(side, side, 1); sheet.position.set(m[F.OX] / 1000 + side / 2, z / 1000 + 0.012, -(m[F.OY] / 1000 + side / 2)); paths = []; if (!nx) return;
  for (let r = 0; r <= m[F.ROOMS]; r++) { const p = flow.route(r); if (p.length > 4) paths.push(measure(Array.from(p))); } for (const f of raw) if (A.IsRun(f.rule)) paths.push(measure(f.line, true)); paths = paths.filter(p => p.len > 300);
}
export function draw(now) {
  sheet.visible = state.on && state.ready && flow.m[F.NX] > 0; dots.visible = sheet.visible && paths.length > 0; if (!dots.visible) return; const z = G.Elevation(table, level) / 1000 + 0.15;
  for (let k = 0; k < DOTS; k++) { const { p, d, len, v } = paths[k % paths.length], at = (now / 1000 * v + k * 7919) % len; let i = 1; while (d[i] < at) i++; const u = (at - d[i - 1]) / (d[i] - d[i - 1] || 1), a = i * 2 - 2; dotPos.set([(p[a] + (p[a + 2] - p[a]) * u) / 1000, z, -(p[a + 1] + (p[a + 3] - p[a + 1]) * u) / 1000], k * 3); }
  dotGeo.attributes.position.needsUpdate = true;
}
/// What the tradition says about this floor, worst first.
export function findings(t, l) {
  const z = G.Elevation(t, l) + 80;
  return raw.map(f => ({ ids: [f.id, f.other].filter(i => i > 0), sev: f.sev, line: A.IsRun(f.rule) ? [...f.line, z] : null, text: A.Name(f.rule), fix: A.Fix(f.rule), why: `${A.Says(f.rule)} (${A.Who(f.rule)}; ${A.Severity(f.sev)})`, tip: `${A.Name(f.rule)}. ${A.Fix(f.rule)}` }));
}
/// Our drawing, second and separate.
export function numbers() {
  const m = flow.m, r = m[F.REACHED], pc = n => Math.round(100 * n / Math.max(1, r)), out = []; if (!state.ready) return ['Drawing...']; if (!m[F.NX]) return ['No floor yet.']; if (!m[F.SOURCES]) return ['No way in: this floor needs a front door or stairs up to it.'];
  if (m[F.RUSH]) out.push(`${pc(m[F.RUSH])} % of the floor lies in a straight rush.`); if (m[F.DEAD]) out.push(`${pc(m[F.DEAD])} % is shut off by furniture.`); if (m[F.SEALED]) out.push(`${(m[F.SEALED] * (m[F.SIZE] / 1000) ** 2).toFixed(1)} m² has no way in.`); return out.length ? out : ['Every room is reached, nothing rushes.'];
}
